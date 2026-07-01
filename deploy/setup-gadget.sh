#!/usr/bin/env bash
# deploy/setup-gadget.sh
# Run once on the Raspberry Pi Zero to configure the USB HID gadget.
# Must be run as root. Source: configfs approach (libcomposite).

set -euo pipefail

GADGET_DIR=/sys/kernel/config/usb_gadget/keyforge

echo "[1/6] Loading modules..."
modprobe libcomposite

echo "[2/6] Creating gadget..."
mkdir -p "$GADGET_DIR"
echo 0x1d6b > "$GADGET_DIR/idVendor"   # Linux Foundation
echo 0x0104 > "$GADGET_DIR/idProduct"  # Multifunction Composite Gadget
echo 0x0100 > "$GADGET_DIR/bcdDevice"
echo 0x0200 > "$GADGET_DIR/bcdUSB"

echo "[3/6] Setting strings..."
mkdir -p "$GADGET_DIR/strings/0x409"
echo "0000000001"          > "$GADGET_DIR/strings/0x409/serialnumber"
echo "KeyForge Project"    > "$GADGET_DIR/strings/0x409/manufacturer"
echo "KeyForge Adapter"    > "$GADGET_DIR/strings/0x409/product"

echo "[4/6] Creating HID function..."
mkdir -p "$GADGET_DIR/functions/hid.usb0"
echo 1    > "$GADGET_DIR/functions/hid.usb0/protocol"   # Keyboard
echo 1    > "$GADGET_DIR/functions/hid.usb0/subclass"   # Boot interface
echo 8    > "$GADGET_DIR/functions/hid.usb0/report_length"

# Standard boot keyboard HID descriptor (63 bytes)
echo -ne '\x05\x01\x09\x06\xa1\x01\x05\x07\x19\xe0\x29\xe7\x15\x00\x25\x01'\
'\x75\x01\x95\x08\x81\x02\x95\x01\x75\x08\x81\x03\x95\x05\x75\x01\x05\x08'\
'\x19\x01\x29\x05\x91\x02\x95\x01\x75\x03\x91\x03\x95\x06\x75\x08\x15\x00'\
'\x25\x65\x05\x07\x19\x00\x29\x65\x81\x00\xc0' \
> "$GADGET_DIR/functions/hid.usb0/report_desc"

echo "[5/6] Creating configuration..."
mkdir -p "$GADGET_DIR/configs/c.1/strings/0x409"
echo "Config 1: HID" > "$GADGET_DIR/configs/c.1/strings/0x409/configuration"
echo 250             > "$GADGET_DIR/configs/c.1/MaxPower"
ln -sf "$GADGET_DIR/functions/hid.usb0" "$GADGET_DIR/configs/c.1/"

echo "[6/6] Enabling gadget..."
UDC=$(ls /sys/class/udc | head -n1)
if [ -z "$UDC" ]; then
  echo "ERROR: No UDC found. Is dwc2 overlay enabled in /boot/config.txt?"
  exit 1
fi
echo "$UDC" > "$GADGET_DIR/UDC"

echo "Gadget configured on $UDC. /dev/hidg0 should now exist."
