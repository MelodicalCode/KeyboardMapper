# KeyForge Adapter

A programmable USB keyboard adapter built on Raspberry Pi Zero. Sits between any standard USB keyboard and a PC, intercepting keystrokes and applying remaps and macros before forwarding them.

```
[USB Keyboard] → [Pi Zero: EvdevInputReader] → [MappingPipeline] → [Pi Zero: HidGadgetWriter] → [PC]
```

## Solution Structure

```
KeyForge.sln
├── src/
│   ├── KeyForge.Core          # Domain models (HidReport, KeyCode, ModifierKey) + interfaces
│   ├── KeyForge.Config        # JSON keymap loader with hot-reload (FileSystemWatcher)
│   ├── KeyForge.Mapping       # Remap and macro engine (MappingPipeline)
│   ├── KeyForge.Linux         # Linux device I/O: EvdevInputReader + HidGadgetWriter
│   └── KeyForge.Service       # .NET Worker Service entry point (systemd-ready)
├── tests/
│   └── KeyForge.Tests         # xUnit tests for core logic
├── deploy/
│   ├── setup-gadget.sh        # One-time Pi Zero HID gadget configuration script
│   └── keyforge.service       # systemd unit file
└── keymap.example.json        # Annotated example keymap
```

## Quick Start Workflow

1. **Dev machine**: Build and test locally
   ```bash
   dotnet build && dotnet test
   ```

2. **Dev machine**: Publish for your Pi's architecture
   ```bash
   dotnet publish src/KeyForge.Service -c Release -r linux-arm --self-contained -o ./publish
   rsync -avz ./publish/ pi@raspberrypi.local:/home/pi/keyforge-build/
   ```

3. **Pi Zero (one-time setup)**: Configure hardware
   ```bash
   # Enable gadget overlay, configure /dev/hidg0, install keymap, start service
   # See "Phase 1: Pi Zero Setup" and "Install as systemd Service" sections below
   ```

4. **Done**: Edit `/etc/keyforge/keymap.json` anytime — service hot-reloads automatically

## Prerequisites

### Development machine
- .NET 10 SDK
- Linux/macOS/Windows with SSH (for Pi deployment)

### Raspberry Pi Hardware (Required for actual operation)
Choose one:
- **Pi Zero original** (2015): ARMv6, 32-bit → publish with `-r linux-arm`
- **Pi Zero 2 W** (2021): ARMv7, 32-bit → publish with `-r linux-arm` (or `-r linux-arm64` if OS is 64-bit)
- **Recommended**: Pi Zero 2 W for ~3x more performance headroom

Common to both:
- Raspberry Pi OS Lite (Bookworm or latest)
- Micro-USB OTG hub or Y-cable (keyboard input + power)
- Stable 5V supply (USB bus-powered often works, use powered hub if device unreliable)

## Phase 1: Pi Zero Setup (One-time, before first run)

### Step 1: Flash OS & enable SSH

Use [Raspberry Pi Imager](https://www.raspberrypi.com/software/):
- Select **Raspberry Pi OS Lite** (Bookworm)
- Enable SSH (Ctrl+Shift+X → Services → SSH)
- Write to SD card

Boot the Pi and verify SSH connectivity:
```bash
ssh pi@raspberrypi.local   # or use the IP from your router
```

### Step 2: Enable dwc2 USB gadget overlay

On the Pi:
```bash
echo "dtoverlay=dwc2" | sudo tee -a /boot/config.txt
echo "dwc2"          | sudo tee -a /etc/modules
echo "libcomposite"  | sudo tee -a /etc/modules
sudo reboot
```

Wait 30 seconds for the Pi to restart, then reconnect:
```bash
ssh pi@raspberrypi.local
```

### Step 3: Configure the HID gadget (creates /dev/hidg0)

Copy the setup script to the Pi and run it:
```bash
# From dev machine:
scp deploy/setup-gadget.sh pi@raspberrypi.local:/tmp/

# On the Pi:
chmod +x /tmp/setup-gadget.sh
sudo /tmp/setup-gadget.sh

# Verify:
ls -la /dev/hidg0
```

You should see `/dev/hidg0` appear. This device is how the Pi sends keyboard reports to the PC.

### Step 4: Install the keymap

On the Pi:
```bash
sudo mkdir -p /etc/keyforge
sudo tee /etc/keyforge/keymap.json > /dev/null << 'EOF'
{
  "ProfileName": "Default",
  "Remaps": {},
  "Macros": {}
}
EOF
```

Or copy your custom config:
```bash
# From dev machine:
scp keymap.example.json pi@raspberrypi.local:/tmp/
# On Pi:
sudo cp /tmp/keymap.example.json /etc/keyforge/keymap.json
sudo nano /etc/keyforge/keymap.json  # edit as needed
```

## Build & Publish

### Debug build (verify compilation)
```bash
dotnet build
```

### Release build & publish for Pi
Determine your Pi's architecture:
```bash
# On the Pi itself:
uname -m
# Output: armv6l (Pi Zero), armv7l (Pi Zero 2 W), aarch64 (Pi 4/5 64-bit)
```

Then publish on your dev machine (self-contained):
```bash
# For Pi Zero / Zero 2 W (32-bit)
dotnet publish src/KeyForge.Service -c Release -r linux-arm --self-contained -o ./publish

# Or for Pi Zero 2 W / Pi 4 (64-bit OS)
dotnet publish src/KeyForge.Service -c Release -r linux-arm64 --self-contained -o ./publish
```

Copy to the Pi over SSH:
```bash
# From your dev machine (assumes pi@raspberrypi.local is set up with SSH key)
rsync -avz ./publish/ pi@raspberrypi.local:/home/pi/keyforge-build/
```

## Install as systemd Service

Once the binary is on the Pi, complete the installation:

```bash
# SSH into the Pi
ssh pi@raspberrypi.local

# Move the build to system location
sudo mv /home/pi/keyforge-build /usr/local/bin/keyforge
sudo chmod +x /usr/local/bin/keyforge/KeyForge.Service

# Create config directory and install example keymap
sudo mkdir -p /etc/keyforge
sudo cp /home/dylan/repos/KeyMapper/keymap.example.json /etc/keyforge/keymap.json
# (If copying from dev machine: scp keymap.example.json pi@raspberrypi.local:/tmp/ first)

# Copy systemd unit and enable service
sudo cp /home/dylan/repos/KeyMapper/deploy/keyforge.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable keyforge
sudo systemctl start keyforge

# Follow logs
sudo journalctl -u keyforge -f
```

Verify it's running:
```bash
systemctl status keyforge
ps aux | grep KeyForge.Service
```

## Keymap Configuration (`keymap.json`)

```json
{
  "ProfileName": "My Profile",
  "Remaps": {
    "CapsLock": "Escape",
    "0x39": "0x29"
  },
  "Macros": {
    "HelloWorld": {
      "TriggerKey": "F11",
      "Steps": [
        { "Key": "H", "Modifiers": "0x02", "DelayMs": 0 },
        { "Key": "I", "Modifiers": "0x00" }
      ]
    }
  }
}
```

Keys can be specified as:
- **Named enum values** — `"CapsLock"`, `"Escape"`, `"F11"`, `"A"`, `"Space"` (see `KeyCode.cs`)
- **Hex HID usage codes** — `"0x39"`, `"0x04"` (USB HID Usage Tables §10)

Modifier bitmask values: `LeftCtrl=0x01`, `LeftShift=0x02`, `LeftAlt=0x04`, `LeftGui=0x08` (combinable).

The service **hot-reloads** when you save `keymap.json` — no restart needed.

## Running Tests

```bash
dotnet test
```

## Hardware Notes

### Choosing a Pi

| Model | Cost | Performance | Architecture | Publish Flag |
|-------|------|-------------|--------------|---|
| **Pi Zero** (original, 2015) | $5 | 1 GHz ARMv6 | 32-bit | `linux-arm` |
| **Pi Zero 2 W** (2021) | $15 | 1 GHz ARMv7 (dual-core) | 32-bit | `linux-arm` |
| **Pi Zero 2 W 64-bit OS** | $15 | 1 GHz ARMv7 (dual-core) | 64-bit | `linux-arm64` |

**Recommendation**: **Pi Zero 2 W** — 3x faster than original, same price.

### USB & Power

- **Single OTG port**: The Pi Zero's micro-USB "USB" port is in OTG mode (device, not host).  
  → Use a **USB OTG hub** or **Y-cable** to attach both the input keyboard and maintain power/gadget output.
- **Power supply**: 
  - PC's USB port: ~500 mA (Pi + keyboard usually OK)
  - Unreliable? Use a **powered USB hub** on the input side
- **Cables matter**: Poor micro-USB cables → flaky connection to Pi or slow behavior

### Latency & Performance

- **Passthrough latency**: <5 ms typical (async I/O bound, not CPU bound)
- **Zero 2 W vs Zero**: ~3x faster clock, so better margin for complex macros and future features
- **Bottleneck**: Often the keyboard's USB reporting rate (8 ms = 125 Hz) or OS scheduling

## Roadmap

| Phase | Feature |
|-------|---------|
| ✅ 1A | OS setup, USB HID gadget output (`/dev/hidg0`) |
| ✅ 1B | Input reading (`EvdevInputReader`), passthrough |
| ✅ 1C | Remaps, macros, JSON config, hot-reload, systemd service |
| 🔲 2A | Layers / profiles, Fn-key toggle |
| 🔲 2B | Bluetooth keyboard input (BlueZ) |
| 🔲 2C | Web config UI (ASP.NET Core minimal API + USB Ethernet gadget) |
| 🔲 2D | GPIO button for profile switch + LED indicator |

## Debugging

```bash
# Watch raw USB traffic (on Linux dev machine)
sudo usbmon

# List input devices on the Pi
cat /proc/bus/input/devices
ls /dev/input/by-id/

# Test gadget output manually (sends 'a' keypress)
printf '\x00\x00\x04\x00\x00\x00\x00\x00' | sudo tee /dev/hidg0 > /dev/null
printf '\x00\x00\x00\x00\x00\x00\x00\x00' | sudo tee /dev/hidg0 > /dev/null

# Follow service logs
sudo journalctl -u keyforge -f
```
