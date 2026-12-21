# OLED Clock

A self-contained .NET 10 service for 128x64 SSD1306 OLED displays connected over Linux I²C. It shows the system IP address, CPU usage, temperature, the FastClock stop reason, and FastClock time/status with the configured clock name.

## Requirements

- 64-bit Linux (`linux-arm64` for 64-bit Raspberry Pi OS or `linux-x64` for x86-64)
- SSD1306 128x64 display connected to an enabled I²C adapter
- A FastClock server reachable over HTTP

The service accesses `/dev/i2c-1` directly by default; no display libraries or .NET runtime installation is needed on the target when using the self-contained publish.

## Build and publish

Run these commands from the repository root. The published bundles are written to `install/`:

```bash
dotnet publish OledStats/OledStats.csproj \
  --configuration Release \
  --runtime linux-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  --output install/linux-arm64

dotnet publish OledStats/OledStats.csproj \
  --configuration Release \
  --runtime linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  --output install/linux-x64
```

## Configuration

Edit `appsettings.json` in the published bundle before installation. The relevant defaults are:

```json
{
  "OledStats": {
    "I2cDevice": "/dev/i2c-1",
    "I2cAddress": 60,
    "Rotation": 1,
    "RefreshIntervalSeconds": 5,
    "TemperaturePath": "/sys/class/thermal/thermal_zone0/temp",
    "FastClock": {
      "ServerAddress": "127.0.0.1",
      "ServerPort": 5000,
      "ClockName": "Demo",
      "PollIntervalSeconds": 2
    }
  }
}
```

`I2cAddress` is decimal `60` (`0x3C`). `ServerAddress` is a hostname or IP address without a scheme; the service uses HTTP and requests `/api/clocks/{ClockName}/time`. The time, running state, and `stoppingReason` data come from the [Tellurian.Trains.ModuleMeetingApp project](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp). Clock status is polled every two seconds by default. The third row shows the stop reason when the clock is stopped; it is blank while the clock is running. The bottom row shows the clock time, a running/stopped icon, and the configured clock name.

## ESP32 firmware

The ESP32 implementations are independent projects with separate source and
setup instructions:

- [Rust / ESP-IDF firmware](./esp32-firmware/README.md)
- [Arduino IDE C++ firmware](./arduino-firmware/README.md)

## Install as a systemd service

Enable I²C on the target and confirm the adapter is available. Copy the contents of the architecture-specific publish folder to `/opt/oled-stats/`:

```bash
sudo install -d -m 0755 /opt/oled-stats
sudo cp -a install/linux-arm64/. /opt/oled-stats/
```

Use `install/linux-x64/` instead on x86-64 Linux. Then install the service account and systemd unit:

```bash
getent group i2c >/dev/null || sudo groupadd --system i2c
id -u oledstats >/dev/null 2>&1 || sudo useradd --system --no-create-home --shell /usr/sbin/nologin oledstats
sudo install -m 0644 /opt/oled-stats/deploy/oled-stats.service /etc/systemd/system/oled-stats.service
sudo systemctl daemon-reload
sudo systemctl enable --now oled-stats
```

Ensure the `i2c` group can access the adapter device. Check service logs with:

```bash
sudo journalctl -u oled-stats -f
```

## GitHub releases

GitHub Actions verifies formatting, builds the service, and creates Linux ARM64 and x64 bundles. Push a version tag such as `v1.0.0` to create a GitHub release containing both self-contained bundles. The local publish outputs under `install/linux-arm64/` and `install/linux-x64/` are excluded from Git.

## License

This project is licensed under the GNU GPL version 3 or (at your option) any later version. See [LICENSE](./LICENSE). Original project attribution is preserved in [NOTICE](./NOTICE).
