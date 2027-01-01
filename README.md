# iamalive

A handbook for the people you would leave behind, on your own server: letters, wishes, and how to look after your home and the machines in it. Later it gains a switch that sends the right pages to the people you chose if you stop checking in.

**This is an early build.** The server starts and answers a health check. You can't write anything in it yet, and nothing is encrypted yet, because there is nothing to encrypt. Don't rely on it for anything that matters.

It is not a legal will and does not replace one.

## Run it

You need Docker with Docker Compose, on amd64 or arm64. Download this repository, then in its folder:

```bash
docker compose up -d --build
```

`http://localhost:8080/health` should answer with `"status":"ok"`.

| Setting | Default | What it does |
|---|---|---|
| `IAMALIVE_PORT` | `8080` | Port on your machine |
| `PUID`, `PGID` | `1000` | User and group that own the data |
| `IAMALIVE_ALLOW_NETWORK_FS` | `false` | Start even if the data is on a network share, where SQLite can corrupt it |

Everything is kept in the `iamalive-data` volume. Before an update changes the database, a copy of it goes to `snapshots` in that volume.

## Work on it

`scripts/check.sh` runs the build, the formatting check, the tests, the image for both platforms and a smoke test on a scratch volume. It needs the .NET 10 SDK and Docker.

## Licence

[AGPL-3.0](LICENSE)
