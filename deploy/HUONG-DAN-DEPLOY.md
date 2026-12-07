# Hướng dẫn đưa DriveX lên hosting (Q5, plan-q2-q5-2026-12-06 Phần B)

Soạn 2026-12-06. Gói deploy đã chạy thử ở chế độ Production trên máy local (CSDL trống): Backend seed **256 xe / 260 tài xế**, tài khoản admin đăng nhập bằng mật khẩu demo mới, `Password123!` bị từ chối (401), PortalWeb phục vụ trang, CSS và trang chi tiết xe `/Catalog/Details/{id}` (200, đúng `PublicApiBaseUrl`). **Chưa chạy thử trên VPS thật** (chưa có host).

## 0. Hai chỗ sửa so với plan

| Plan ghi | Đúng là | Lý do |
|---|---|---|
| baseUrl app = `https://<tên-miền>/api` | `https://<tên-miền>` (**không** có `/api`) | Mọi lời gọi trong app đã tự thêm `/api/...`; thêm nữa thành `/api/api/...` → lỗi 404 |
| Proxy chỉ `/api` → Backend | `/api/*` **và** `/hubs/*` → Backend | SignalR (chuông thông báo, realtime) nằm ở `/hubs/realtime`; thiếu thì realtime chết |

Dùng **một tên miền** cho cả web lẫn API (không tách `api.<miền>`): ảnh xe do PortalWeb phục vụ ở `/images/...`, app ghép `baseUrl + /images/...`, nên chung miền thì ảnh, API, SignalR đều đúng.

## 1. Đã sửa trong code để chạy được trên host

- **Backend + PortalWeb** tin header `X-Forwarded-For/Proto` từ proxy cùng máy (Caddy), để biết request gốc là HTTPS.
- **PortalWeb**: thêm khóa `PublicApiBaseUrl`, là địa chỉ Backend mà **trình duyệt** dùng (SignalR, lịch xe). `ApiBaseUrl` vẫn là địa chỉ nội bộ server gọi (`http://127.0.0.1:5199`). Local không đặt `PublicApiBaseUrl` thì dùng như cũ.
- **Mật khẩu demo**: biến `Seed__DemoPassword` (≥ 8 ký tự). Khi CSDL trống được tạo lần đầu, mọi tài khoản demo (admin, điều phối, khách, 260 tài xế) dùng mật khẩu này thay vì `Password123!` (đã công khai trên GitHub). Local và test không đặt thì giữ `Password123!`.
- **App Flutter (cả 2 app)**: nhận địa chỉ Backend lúc build bằng `--dart-define=API_BASE_URL=...`; không truyền thì vẫn `10.0.2.2:5199` như cũ, không phải sửa code mỗi lần.

## 2. Chuẩn bị trên máy local

```powershell
D:\DoAnCuNhan\CarRentalSystem\deploy\publish.ps1
```
Ra file `deploy\out\drivex-bundle.tar.gz` (~75 MB): Backend + PortalWeb đã publish, 2 service Python, file systemd, Caddyfile, file env mẫu. Gói **không** chứa `carrental.db`, `appsettings.Development.json`, file ánh xạ `v7-carid-vehicle-map.json`, ảnh upload local hay mật khẩu nào. `deploy/out/` đã bị git bỏ qua.

## 3. Trên VPS (Ubuntu 24.04, RAM ≥ 2 GB)

Thay `TEN-MIEN.example` bằng tên miền thật; tên miền phải trỏ (bản ghi A) về IP của VPS **trước** khi chạy Caddy.

```bash
# 3.1 Phần mềm
sudo apt update && sudo apt install -y software-properties-common curl
sudo add-apt-repository -y ppa:dotnet/backports && sudo apt install -y aspnetcore-runtime-10.0
sudo add-apt-repository -y ppa:deadsnakes/ppa && sudo apt install -y python3.11 python3.11-venv
sudo apt install -y caddy

# 3.2 User + thư mục
sudo useradd --system --home /opt/drivex --shell /usr/sbin/nologin drivex
sudo mkdir -p /opt/drivex /etc/drivex
# (máy local) scp deploy\out\drivex-bundle.tar.gz user@IP:/tmp/
sudo tar -xzf /tmp/drivex-bundle.tar.gz -C /opt   # → /opt/drivex/{backend,portal,RecommendationService,Recommender,...}

# 3.3 Python (2 service dùng chung 1 venv, phiên bản khóa giống lần chạy local ra số trong bài)
sudo python3.11 -m venv /opt/drivex/venv
sudo /opt/drivex/venv/bin/pip install -r /opt/drivex/requirements-python.lock.txt

# 3.4 Bí mật (KHÔNG commit, không gửi qua chat)
sudo cp /opt/drivex/backend.env.example /etc/drivex/backend.env
sudo cp /opt/drivex/portal.env.example  /etc/drivex/portal.env
sudo nano /etc/drivex/backend.env   # Jwt__Key = chuỗi ngẫu nhiên (openssl rand -base64 48), Seed__DemoPassword, Gmail nếu bật
sudo nano /etc/drivex/portal.env    # PublicApiBaseUrl=https://TEN-MIEN.example
sudo chmod 600 /etc/drivex/*.env

sudo chown -R drivex:drivex /opt/drivex

# 3.5 Dịch vụ
sudo cp /opt/drivex/systemd/*.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now drivex-v7 drivex-recommender   # V7 lần đầu tải dataset + train RF (~1 phút)
sudo systemctl enable --now drivex-backend drivex-portal

# 3.6 HTTPS
sudo cp /opt/drivex/Caddyfile /etc/caddy/Caddyfile && sudo nano /etc/caddy/Caddyfile   # sửa tên miền
sudo systemctl reload caddy

# 3.7 Tường lửa: chỉ mở SSH + 80/443
sudo ufw allow OpenSSH && sudo ufw allow 80 && sudo ufw allow 443 && sudo ufw enable
```

## 4. Kiểm tra sau khi lên (B.2 #8, B.3)

```bash
journalctl -u drivex-backend -n 200 | grep -E "V7 vehicle sync done|Demo drivers|Email delivery"
#   mong đợi: catalog=250, inserted=250 · created 257, active 260 (B 235 · C 15 · D1+ 10)
curl -s https://TEN-MIEN.example/api/vehicles | python3 -c "import sys,json; print(len(json.load(sys.stdin)))"   # 256
curl -s http://127.0.0.1:8000/health; curl -s http://127.0.0.1:8001/health
```
Rồi mở `https://TEN-MIEN.example`: đăng nhập admin / điều phối / khách (mật khẩu = `Seed__DemoPassword`), xem trang Gợi ý, chạy 1 đơn: đặt → ký → cọc → phân công → hoàn thành.

## 5. Build APK trỏ về host

```powershell
cd D:\DoAnCuNhan\CarRentalSystem\CustomerApp
flutter build apk --release --dart-define=API_BASE_URL=https://TEN-MIEN.example
cd ..\DriverApp
flutter build apk --release --dart-define=API_BASE_URL=https://TEN-MIEN.example
```
APK nằm ở `build\app\outputs\flutter-apk\app-release.apk` của từng app. (Đang ký bằng khóa debug: đủ để cài thử và demo, không đưa lên Play Store.)

## 6. Vận hành

- **Sao lưu CSDL** (SQLite 1 file): `sudo systemctl stop drivex-backend && sudo cp /opt/drivex/backend/carrental.db ~/backup-$(date +%F).db && sudo systemctl start drivex-backend`.
- **Cập nhật code**: chạy lại `publish.ps1`, chép gói lên, giải nén ra thư mục tạm rồi thay `backend/` và `portal/`, **giữ nguyên** `backend/carrental.db`, `backend/Data/v7-carid-vehicle-map.json`, `backend/App_Data/` (giấy tờ khách) và `portal/wwwroot/images/vehicles/uploads/` (ảnh admin tải lên); sau đó `sudo systemctl restart drivex-backend drivex-portal`.
- Nếu dùng Python 3.12 có sẵn của Ubuntu thay vì 3.11: chạy được, nhưng các số ML trong bài là của Python 3.11 + scikit-learn 1.8.0, nên ghi rõ nếu đo lại trên host.

## 7. Hạn chế vẫn ghi vào bài (không giấu)

Thanh toán chỉ mô phỏng; JWT lưu dạng thường trong app; SQLite một file; APK ký khóa debug; Gmail chỉ chạy khi đã điền App Password trên host (chưa điền thì Backend dùng NullEmailSender, báo gửi thành công nhưng không gửi thật).
