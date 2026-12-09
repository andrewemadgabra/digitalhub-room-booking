import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, EMPTY, finalize, of, switchMap, tap } from 'rxjs';
import { apiMessage, Booking, BookingApi, Room } from './booking-api';
import { bookingTimeError, officeNow } from './office-time';

@Component({
  selector: 'app-root',
  imports: [ReactiveFormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly api = inject(BookingApi);
  private readonly destroy = inject(DestroyRef);
  private readonly refresh = signal(0);

  protected readonly rooms = signal<Room[]>([]);
  protected readonly room = signal<Room | null>(null);
  protected readonly date = signal(officeNow().slice(0, 10));
  protected readonly bookings = signal<Booking[]>([]);
  protected readonly roomsLoading = signal(true);
  protected readonly scheduleLoading = signal(false);
  protected readonly mutating = signal(false);
  protected readonly roomsError = signal('');
  protected readonly scheduleError = signal('');
  protected readonly actionError = signal('');
  protected readonly notice = signal('');

  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(120), Validators.pattern(/\S/)]],
    bookedBy: ['', [Validators.required, Validators.maxLength(120), Validators.pattern(/\S/)]],
    start: ['09:00', Validators.required],
    end: ['10:00', Validators.required],
  });

  constructor() {
    const selection = computed(() => ({
      room: this.room(),
      date: this.date(),
      revision: this.refresh(),
    }));

    toObservable(selection).pipe(
      switchMap(({ room, date }) => {
        this.scheduleError.set('');
        this.bookings.set([]);
        this.scheduleLoading.set(!!room && !!date);
        if (!room || !date) return EMPTY;

        return this.api.schedule(room.id, date).pipe(
          catchError((error: unknown) => {
            this.scheduleError.set(apiMessage(error, 'Could not load the schedule.'));
            return of([]);
          }),
        );
      }),
      takeUntilDestroyed(this.destroy),
    ).subscribe((bookings) => {
      this.bookings.set(bookings);
      this.scheduleLoading.set(false);
    });

    this.loadRooms();
  }

  protected loadRooms() {
    this.roomsLoading.set(true);
    this.roomsError.set('');
    this.api.rooms().pipe(
      takeUntilDestroyed(this.destroy),
      finalize(() => this.roomsLoading.set(false)),
    ).subscribe({
      next: (rooms) => {
        this.rooms.set(rooms);
        this.room.set(rooms[0] ?? null);
      },
      error: (error: unknown) => this.roomsError.set(apiMessage(error, 'Could not load rooms.')),
    });
  }

  protected selectRoom(room: Room) {
    this.clearFeedback();
    this.room.set(room);
  }

  protected selectDate(date: string) {
    this.clearFeedback();
    this.date.set(date);
  }

  protected reloadSchedule() {
    this.refresh.update((value) => value + 1);
  }

  protected reserve() {
    const room = this.room();
    const date = this.date();
    if (!room || !date || this.mutating()) return;

    this.clearFeedback();
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.actionError.set('Enter a title, a name or email, and both times. Text fields allow up to 120 characters.');
      return;
    }

    const { title, bookedBy, start, end } = this.form.getRawValue();
    const error = bookingTimeError(date, start, end, officeNow());
    if (error) {
      this.actionError.set(error);
      return;
    }

    this.mutating.set(true);
    this.api.create({
      roomId: room.id,
      title: title.trim(),
      bookedBy: bookedBy.trim(),
      startTime: `${date}T${start}:00`,
      endTime: `${date}T${end}:00`,
    }).pipe(
      tap(() => {
        this.form.reset({ title: '', bookedBy: '', start, end });
        this.notice.set('Booking confirmed.');
      }),
      takeUntilDestroyed(this.destroy),
      finalize(() => this.mutating.set(false)),
    ).subscribe({
      next: () => this.reloadSchedule(),
      error: (error: unknown) => {
        this.actionError.set(apiMessage(error, 'Could not create the booking.'));
        this.reloadSchedule();
      },
    });
  }

  protected cancel(booking: Booking) {
    if (this.mutating() || !window.confirm(`Cancel “${booking.title}”?`)) return;
    this.clearFeedback();
    this.mutating.set(true);
    this.api.cancel(booking.id).pipe(
      takeUntilDestroyed(this.destroy),
      finalize(() => this.mutating.set(false)),
    ).subscribe({
      next: () => {
        this.notice.set('Booking cancelled.');
        this.reloadSchedule();
      },
      error: (error: unknown) => {
        this.actionError.set(apiMessage(error, 'Could not cancel the booking.'));
        this.reloadSchedule();
      },
    });
  }

  private clearFeedback() {
    this.actionError.set('');
    this.notice.set('');
  }
}
