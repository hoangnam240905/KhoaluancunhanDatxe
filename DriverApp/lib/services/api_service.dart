import 'dart:convert';
import 'dart:typed_data';
import 'timed_http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import '../config/api_config.dart';
import '../models/models.dart';
import 'realtime_service.dart';

class AuthService {
  static const _tokenKey = 'driver_auth_token';
  static const _userKey = 'driver_auth_user';

  Future<void> saveAuth(AuthResponse auth) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_tokenKey, auth.token);
    await prefs.setString(
      _userKey,
      jsonEncode({
        'userId': auth.userId,
        'email': auth.email,
        'fullName': auth.fullName,
        'role': auth.role,
        'expiresAt': auth.expiresAt.toIso8601String(),
      }),
    );
  }

  Future<String?> getToken() async {
    final prefs = await SharedPreferences.getInstance();
    return prefs.getString(_tokenKey);
  }

  Future<AuthResponse?> getAuth() async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString(_tokenKey);
    final userJson = prefs.getString(_userKey);
    if (token == null || userJson == null) return null;
    final user = jsonDecode(userJson) as Map<String, dynamic>;
    return AuthResponse(
      token: token,
      userId: user['userId'] as int,
      email: user['email'] as String,
      fullName: user['fullName'] as String,
      role: user['role'] as String,
      expiresAt: DateTime.parse(user['expiresAt'] as String),
    );
  }

  Future<void> logout() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(_tokenKey);
    await prefs.remove(_userKey);
  }
}

class ApiService {
  final AuthService authService = AuthService();
  final RealtimeService realtime = RealtimeService();

  Future<void> connectRealtime() async {
    final token = await authService.getToken();
    if (token != null) await realtime.connect(token);
  }

  Future<void> disconnectRealtime() async {
    await realtime.disconnect();
  }

  Future<Map<String, String>> _headers({bool auth = false}) async {
    final headers = {'Content-Type': 'application/json'};
    if (auth) {
      final token = await authService.getToken();
      if (token != null) headers['Authorization'] = 'Bearer $token';
    }
    return headers;
  }

  String _errorMessage(http.Response response) {
    try {
      final decoded = jsonDecode(response.body);
      if (decoded is Map<String, dynamic>) {
        final message = decoded['message'] as String?;
        if (message != null && message.isNotEmpty) return message;
        final title = decoded['title'] as String?;
        if (title != null && title.isNotEmpty) return title;
      }
    } catch (_) {}
    if (response.statusCode == 400) {
      return 'Yêu cầu không hợp lệ. Kiểm tra trạng thái chuyến và thử lại.';
    }
    if (response.statusCode == 401) {
      return 'Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.';
    }
    return 'Lỗi ${response.statusCode}';
  }

  String _successMessage(http.Response response, String fallback) {
    try {
      final decoded = jsonDecode(response.body);
      if (decoded is Map<String, dynamic>) {
        final message = decoded['message'] as String?;
        if (message != null && message.isNotEmpty) return message;
      }
    } catch (_) {}
    return fallback;
  }

  Future<AuthResponse> login(String email, String password) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/auth/login'),
      headers: await _headers(),
      body: jsonEncode({'email': email, 'password': password}),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final auth = AuthResponse.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
    if (auth.role != 'Driver') {
      throw Exception(
        'Tài khoản này không phải tài xế. DriverApp chỉ dành cho tài xế.',
      );
    }
    await authService.saveAuth(auth);
    return auth;
  }

  /// Driver sign-up (plan1.md Phần D): the account starts "Chờ xác minh".
  /// Sends an OTP by email when the account exists (the API never says whether it does).
  Future<String> forgotPassword(String email) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/auth/forgot-password'),
      headers: await _headers(),
      body: jsonEncode({'email': email}),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return _successMessage(response, 'Nếu email tồn tại, mã OTP đã được gửi.');
  }

  Future<void> resetPassword({
    required String email,
    required String otp,
    required String newPassword,
    required String confirmPassword,
  }) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/auth/reset-password'),
      headers: await _headers(),
      body: jsonEncode({
        'email': email,
        'otp': otp,
        'newPassword': newPassword,
        'confirmPassword': confirmPassword,
      }),
    );
    if (response.statusCode != 200 && response.statusCode != 204) {
      throw Exception(_errorMessage(response));
    }
  }

  Future<AuthResponse> registerDriver({
    required String fullName,
    required String email,
    required String phone,
    required String password,
    required String confirmPassword,
  }) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/auth/register-driver'),
      headers: await _headers(),
      body: jsonEncode({
        'fullName': fullName,
        'email': email,
        'phone': phone,
        'password': password,
        'confirmPassword': confirmPassword,
      }),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final auth = AuthResponse.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
    await authService.saveAuth(auth);
    return auth;
  }

  // ---- Licence verification (plan1.md Phần D) + photos (Phần F) ----

  Future<DriverVerification> getMyVerification() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/verification'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return DriverVerification.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  Future<List<LicenseClassOption>> getLicenseClasses() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/license-classes'),
      headers: await _headers(),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body);
    if (list is! List) return [];
    return list
        .whereType<Map<String, dynamic>>()
        .map(LicenseClassOption.fromJson)
        .toList();
  }

  Future<DriverVerification> updateMyLicense({
    required String licenseNumber,
    required String licenseClass,
    DateTime? licenseIssueDate,
    required DateTime licenseExpiry,
    String? idNumber,
  }) async {
    String day(DateTime d) =>
        '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
    final response = await http.put(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/license'),
      headers: await _headers(auth: true),
      body: jsonEncode({
        'licenseNumber': licenseNumber,
        'licenseClass': licenseClass,
        'licenseIssueDate': licenseIssueDate == null ? null : day(licenseIssueDate),
        'licenseExpiry': day(licenseExpiry),
        'idNumber': (idNumber == null || idNumber.trim().isEmpty) ? null : idNumber.trim(),
      }),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return DriverVerification.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  /// Phase 9: add a licence (licenseId null) or correct one licence; the ID-card number goes with it.
  Future<DriverVerification> saveMyLicence({
    int? licenseId,
    required String licenseNumber,
    required String licenseClass,
    DateTime? licenseIssueDate,
    required DateTime licenseExpiry,
    String? idNumber,
  }) async {
    String day(DateTime d) =>
        '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
    final body = jsonEncode({
      'licenseNumber': licenseNumber,
      'licenseClass': licenseClass,
      'licenseIssueDate': licenseIssueDate == null ? null : day(licenseIssueDate),
      'licenseExpiry': day(licenseExpiry),
      'idNumber': (idNumber == null || idNumber.trim().isEmpty) ? null : idNumber.trim(),
    });
    final headers = await _headers(auth: true);
    final response = licenseId == null
        ? await http.post(Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/licenses'), headers: headers, body: body)
        : await http.put(Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/licenses/$licenseId'), headers: headers, body: body);
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return DriverVerification.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  /// Upload one side of the licence / ID card (JPG or PNG, max 5 MB — checked by the Backend).
  /// A licence side names its licence (Phase 9); ID-card sides belong to the driver.
  Future<void> uploadDocument(String type, Uint8List bytes, String fileName, {int? licenseId}) async {
    final token = await authService.getToken();
    final request = http.MultipartRequest(
      'POST',
      Uri.parse('${ApiConfig.baseUrl}/api/documents'),
    );
    if (token != null) request.headers['Authorization'] = 'Bearer $token';
    request.fields['type'] = type;
    if (licenseId != null) request.fields['licenseId'] = '$licenseId';
    request.files.add(
      http.MultipartFile.fromBytes('file', bytes, filename: fileName),
    );
    final response = await http.Response.fromStream(await http.send(request));
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
  }

  String documentFileUrl(int documentId) =>
      '${ApiConfig.baseUrl}/api/documents/$documentId/file';

  Future<Map<String, String>> authHeaders() async {
    final token = await authService.getToken();
    return token == null ? {} : {'Authorization': 'Bearer $token'};
  }

  // ---- Two-sided vehicle check (plan1.md Phần A) ----

  Future<List<InspectionDispute>> getTripDisputes(int assignmentId) async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/disputes'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body);
    if (list is! List) return [];
    return list
        .whereType<Map<String, dynamic>>()
        .map(InspectionDispute.fromJson)
        .toList();
  }

  /// "Phụ lục đổi xe" of a trip (plan1.md Phần I); the trip's driver may read it.
  Future<List<VehicleChange>> getVehicleChanges(int bookingId) async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/bookings/$bookingId/vehicle-changes'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body);
    if (list is! List) return [];
    return list
        .whereType<Map<String, dynamic>>()
        .map(VehicleChange.fromJson)
        .toList();
  }

  Future<String> raiseDispute(int assignmentId, String note) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/dispute'),
      headers: await _headers(auth: true),
      body: jsonEncode({'note': note}),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return _successMessage(response, 'Đã báo sai lệch cho điều phối.');
  }

  Future<String> remindDispatcher(int assignmentId) async {
    final response = await http.post(
      Uri.parse(
        '${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/remind-dispatcher',
      ),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return _successMessage(response, 'Đã nhắc điều phối.');
  }

  Future<void> changePassword({
    required String oldPassword,
    required String newPassword,
  }) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/auth/change-password'),
      headers: await _headers(auth: true),
      body: jsonEncode({
        'oldPassword': oldPassword,
        'newPassword': newPassword,
      }),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
  }

  Future<UserProfile> getMe() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/auth/me'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return UserProfile.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  Future<DriverProfile> getMyDriverProfile() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/me'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return DriverProfile.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  // ---- Notifications (history; realtime only pushes new ones) ----

  Future<List<DriverNotification>> getNotifications() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/notifications'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body);
    if (list is! List) return [];
    return list
        .whereType<Map<String, dynamic>>()
        .map(DriverNotification.fromJson)
        .toList();
  }

  Future<DriverNotification> markNotificationRead(int id) async {
    final response = await http.patch(
      Uri.parse('${ApiConfig.baseUrl}/api/notifications/$id/read'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return DriverNotification.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  Future<void> markAllNotificationsRead() async {
    final response = await http.patch(
      Uri.parse('${ApiConfig.baseUrl}/api/notifications/read-all'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
  }

  Future<List<DriverBooking>> getMyTrips() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/trips'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body);
    if (list is! List) return [];
    final parsed = <DriverBooking>[];
    for (final item in list) {
      if (item is Map<String, dynamic>) {
        parsed.add(DriverBooking.fromJson(item));
      }
    }
    return TripFilters.forDriver(parsed);
  }

  Future<DriverProfile> updateStatus(String status) async {
    final response = await http.patch(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/status'),
      headers: await _headers(auth: true),
      body: jsonEncode({'status': status}),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return DriverProfile.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }

  Future<String> acceptTrip(int assignmentId) async {
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/accept'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return _successMessage(response, 'Đã nhận chuyến.');
  }

  Future<String> startTrip(
    int assignmentId, {
    required double odometerKm,
    required double fuelLevel,
    String? exteriorCondition,
    String? technicalCondition,
    String? notes,
  }) async {
    final body = VehicleCondition.toJson(
      odometerKm: odometerKm,
      fuelLevel: fuelLevel,
      exteriorCondition: exteriorCondition,
      technicalCondition: technicalCondition,
      notes: notes,
    );
    final response = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/start'),
      headers: await _headers(auth: true),
      body: jsonEncode(body),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return _successMessage(response, 'Đã xác nhận tình trạng xe và bắt đầu chuyến.');
  }

  Future<List<VehicleInspection>> getBookingInspections(int bookingId) async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/bookings/$bookingId/inspections'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body);
    if (list is! List) return [];
    return list
        .whereType<Map<String, dynamic>>()
        .map(VehicleInspection.fromJson)
        .toList();
  }

  Future<String> completeTrip(
    int assignmentId, {
    double? odometerKm,
    double? fuelLevel,
    String? condition,
    String? notes,
    String? exteriorCondition,
    String? technicalCondition,
    List<String> damageItems = const [],
    double? damageEstimate,
    String? damageNote,
    String? leftItems,
  }) async {
    final body = VehicleCondition.toJson(
      odometerKm: odometerKm,
      fuelLevel: fuelLevel,
      condition: condition,
      notes: notes,
      exteriorCondition: exteriorCondition,
      technicalCondition: technicalCondition,
    );
    // C8: damage / belongings found at return.
    if (body != null) {
      if (damageItems.isNotEmpty) body['damageItems'] = damageItems;
      if (damageEstimate != null && damageEstimate > 0) body['damageEstimate'] = damageEstimate;
      final dn = damageNote?.trim();
      if (dn != null && dn.isNotEmpty) body['damageNote'] = dn;
      final li = leftItems?.trim();
      if (li != null && li.isNotEmpty) body['leftItems'] = li;
    }
    final response = await http.post(
      Uri.parse(
        '${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/complete',
      ),
      headers: await _headers(auth: true),
      body: body == null ? null : jsonEncode(body),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    return _successMessage(response, 'Đã hoàn thành chuyến.');
  }

  Future<List<IncidentReport>> getMyIncidents() async {
    final response = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/drivers/me/incidents'),
      headers: await _headers(auth: true),
    );
    if (response.statusCode != 200) throw Exception(_errorMessage(response));
    final list = jsonDecode(response.body) as List<dynamic>;
    return list
        .map((e) => IncidentReport.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<IncidentReport> reportIncident({
    required int assignmentId,
    required String incidentType,
    required String description,
  }) async {
    final response = await http.post(
      Uri.parse(
        '${ApiConfig.baseUrl}/api/drivers/trips/$assignmentId/incidents',
      ),
      headers: await _headers(auth: true),
      body: jsonEncode({
        'incidentType': incidentType,
        'description': description,
      }),
    );
    if (response.statusCode != 201 && response.statusCode != 200) {
      throw Exception(_errorMessage(response));
    }
    return IncidentReport.fromJson(
      jsonDecode(response.body) as Map<String, dynamic>,
    );
  }
}
