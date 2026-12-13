#!/usr/bin/env bash
set -euo pipefail

cd /opt/vracademy/deploy/hetzner
[[ -f .env && -f backup.sh ]] || { echo "Incomplete deployment." >&2; exit 1; }
install -m 0644 vracademy-backup.service vracademy-backup.timer /etc/systemd/system/
systemctl daemon-reload
systemctl start vracademy-backup.service
systemctl enable --now vracademy-backup.timer
systemctl list-timers vracademy-backup.timer
