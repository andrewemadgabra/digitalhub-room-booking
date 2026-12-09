import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface Room {
  id: number;
  name: string;
  capacity: number;
  floor: number;
}

export interface BookingRequest {
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
}

export interface Booking extends BookingRequest {
  id: number;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class BookingApi {
  private readonly http = inject(HttpClient);

  rooms() {
    return this.http.get<Room[]>('/api/rooms');
  }

  schedule(roomId: number, date: string) {
    return this.http.get<Booking[]>(`/api/rooms/${roomId}/bookings`, { params: { date } });
  }

  create(booking: BookingRequest) {
    return this.http.post<Booking>('/api/bookings', booking);
  }

  cancel(id: number) {
    return this.http.delete<void>(`/api/bookings/${id}`);
  }
}

export function apiMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  const problem = error.error;
  if (typeof problem?.detail === 'string') return problem.detail;
  if (problem?.errors) {
    const messages = Object.values(problem.errors).flat();
    if (messages.every((message) => typeof message === 'string')) return messages.join(' ');
  }
  return fallback;
}
