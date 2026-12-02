# Sunucu kurulumu (DigitalOcean, Ubuntu)

Bilgisayarından dosyaları sunucuya kopyala (`SUNUCU_IP` yerine droplet adresin):

    scp boks_relay.py boks-relay.service root@SUNUCU_IP:/tmp/

Sunucuda:

    mkdir -p /opt/boksparti
    mv /tmp/boks_relay.py /opt/boksparti/
    mv /tmp/boks-relay.service /etc/systemd/system/
    systemctl daemon-reload
    systemctl enable --now boks-relay
    ufw allow 47800/tcp        # ufw kullanıyorsan
    systemctl status boks-relay

DigitalOcean panelinde Cloud Firewall varsa 47800/TCP girişini de aç.
Oyunda: Online > Sunucu adresi alanına SUNUCU_IP yaz.

Günlük: `journalctl -u boks-relay -f`   Kaldırma: `systemctl disable --now boks-relay`
