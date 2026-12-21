# OLED Stats .NET Installer Bundle

This is a self-contained .NET 10 service bundle for 64-bit Linux. The archive is named for its target architecture (`linux-arm64` for 64-bit Raspberry Pi OS or `linux-x64` for x86-64 Linux).

Unpack the archive on the target device, change to the extracted directory containing `OledStats`, and copy its contents to `/opt/oled-stats/`:

```bash
sudo install -d -m 0755 /opt/oled-stats
sudo cp -a . /opt/oled-stats/
```

Then create the service account, install the unit, and start the service:

```bash
getent group i2c >/dev/null || sudo groupadd --system i2c
id -u oledstats >/dev/null 2>&1 || sudo useradd --system --no-create-home --shell /usr/sbin/nologin oledstats
sudo install -m 0644 /opt/oled-stats/deploy/oled-stats.service /etc/systemd/system/oled-stats.service
sudo systemctl daemon-reload
sudo systemctl enable --now oled-stats
```

The service runs as `oledstats` and uses the `i2c` supplementary group. Ensure that group can access the OLED's I2C device (typically `/dev/i2c-1`).

Configure the display and refresh interval in `/opt/oled-stats/appsettings.json`. The `OledStats:FastClock` settings select the FastClock API hostname/IP (`ServerAddress`), HTTP port (`ServerPort`), and clock instance (`ClockName`). The service reads `GET /api/clocks/{ClockName}/time`, including the `stoppingReason` field, polling every two seconds by default. For example, a local clock server at `http://127.0.0.1:5000` uses address `127.0.0.1` and port `5000`. The third row shows the stop reason when the clock is stopped and is blank while running. The bottom row shows the clock's `HH:mm` time, a play/stop icon, and the configured clock name in the lower-right corner (long names are shortened). If the API is unavailable it shows `--:--` and an unknown-status icon. The default I2C address is `60` decimal (`0x3C`). Check logs with:

```bash
sudo journalctl -u oled-stats -f
```
