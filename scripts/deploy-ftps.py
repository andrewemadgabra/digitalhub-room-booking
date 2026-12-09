"""Upload an IIS publish directory through the site's scoped FTPS account."""

from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import os
import subprocess
import sys
from urllib.parse import quote


def deploy(directory):
    host = os.environ["SITE4NOW_FTPS_HOST"]
    username = os.environ["SITE4NOW_FTPS_USERNAME"]
    password = os.environ["SITE4NOW_FTPS_PASSWORD"]
    if not (directory / "web.config").is_file() or not (directory / "wwwroot/index.html").is_file():
        raise SystemExit("The IIS publish directory is incomplete.")

    credential = f"{username}:{password}".replace("\\", "\\\\").replace('"', '\\"')
    config = f'user = "{credential}"\n'.encode()

    def ftps(path="", *args):
        return subprocess.run(
            ["curl", "--ssl-reqd", "--silent", "--show-error", "--fail",
             "--connect-timeout", "15", "--max-time", "120", "--config", "-",
             *args, f"ftp://{host}/{quote(path, safe='/')}"],
            input=config, stdout=subprocess.PIPE, check=True,
        ).stdout

    existing = set(ftps("", "--list-only").decode().splitlines())
    placeholder = {"index.html", "index.hosting-default.html", "app_offline.htm"}
    if not ("RoomBooking.Api.dll" in existing or existing <= placeholder):
        raise SystemExit("The FTP root contains another site. Check the scoped FTP account.")

    offline = directory / "app_offline.htm"
    offline.write_text("Meeting rooms will be back shortly.", encoding="utf-8")
    try:
        ftps("app_offline.htm", "--upload-file", str(offline))
    finally:
        offline.unlink(missing_ok=True)

    if "RoomBooking.Api.dll" not in existing and "index.html" in existing:
        ftps("", "--list-only", "--quote", "RNFR index.html", "--quote", "RNTO index.hosting-default.html")

    def upload(file):
        relative = file.relative_to(directory).as_posix()
        ftps(relative, "--ftp-create-dirs", "--upload-file", str(file))

    def is_iis_file(file):
        parts = file.relative_to(directory).parts
        return file.is_file() and (parts[0] != "runtimes" or parts[1].startswith("win"))

    files = sorted(file for file in directory.rglob("*") if is_iis_file(file))
    # Make directory creation deterministic before parallel transfers.
    directories = {file.parent for file in files if file.parent != directory}
    for folder in sorted(directories):
        relative = folder.relative_to(directory).as_posix()
        ftps(f"{relative}/", "--ftp-create-dirs", "--list-only")

    with ThreadPoolExecutor(max_workers=4) as workers:
        list(workers.map(upload, files))

    ftps("", "--list-only", "--quote", "DELE app_offline.htm")
    print(f"Uploaded {len(files)} files over FTPS.")


if __name__ == "__main__":
    deploy(Path(sys.argv[1]))
