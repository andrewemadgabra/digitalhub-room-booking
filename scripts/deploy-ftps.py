"""Upload an IIS publish directory through the site's scoped FTPS account."""

import io
import os
from pathlib import Path
import ssl
import sys
from ftplib import FTP_TLS, error_perm


def ensure_directory(session, directory, created):
    if directory in created:
        return
    try:
        session.mkd(directory)
    except error_perm:
        original = session.pwd()
        session.cwd(directory)
        session.cwd(original)
    created.add(directory)


def deploy(directory):
    host = os.environ["SITE4NOW_FTPS_HOST"]
    user = os.environ["SITE4NOW_FTPS_USERNAME"]
    password = os.environ["SITE4NOW_FTPS_PASSWORD"]
    if not (directory / "web.config").is_file() or not (directory / "wwwroot/index.html").is_file():
        raise SystemExit("The IIS publish directory is incomplete.")

    context = ssl.create_default_context()
    with FTP_TLS(context=context, timeout=60) as session:
        session.connect(host)
        session.login(user, password)
        session.prot_p()
        existing = {Path(name).name for name in session.nlst()}
        if not ("RoomBooking.Api.dll" in existing or existing <= {"index.html", "index.hosting-default.html"}):
            raise SystemExit("The FTP root contains another site. Check the scoped FTP account.")

        session.storbinary("STOR app_offline.htm", io.BytesIO(b"Meeting rooms will be back shortly."))
        if "RoomBooking.Api.dll" not in existing and "index.html" in existing:
            session.rename("index.html", "index.hosting-default.html")

        created = {""}
        count = 0
        for file in sorted(directory.rglob("*")):
            if not file.is_file():
                continue
            relative = file.relative_to(directory)
            for parent in reversed(relative.parents):
                ensure_directory(session, parent.as_posix() if parent.parts else "", created)
            with file.open("rb") as content:
                session.storbinary(f"STOR {relative.as_posix()}", content)
            count += 1
        session.delete("app_offline.htm")
        print(f"Uploaded {count} files over FTPS.")


if __name__ == "__main__":
    deploy(Path(sys.argv[1]))
