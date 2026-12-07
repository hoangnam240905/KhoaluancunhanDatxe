class AuthResponse {
  final String token;
  final int userId;
  final String email;
  final String fullName;
  final String role;
  final DateTime expiresAt;

  AuthResponse({
    required this.token,
    required this.userId,
    required this.email,
    required this.fullName,
    required this.role,
    required this.expiresAt,
  });

  factory AuthResponse.fromJson(Map<String, dynamic> json) => AuthResponse(
    token: json['token'] as String,
    userId: json['userId'] as int,
    email: json['email'] as String,
    fullName: json['fullName'] as String,
    role: json['role'] as String,
    expiresAt: DateTime.parse(json['expiresAt'] as String),
  );
}

class RegisterPendingResponse {
  final String email;
  final String message;
  final bool requiresVerification;
  final String? devOtp;

  RegisterPendingResponse({
    required this.email,
    required this.message,
    required this.requiresVerification,
    this.devOtp,
  });

  factory RegisterPendingResponse.fromJson(Map<String, dynamic> json) =>
      RegisterPendingResponse(
        email: json['email'] as String,
        message: json['message'] as String,
        requiresVerification: json['requiresVerification'] as bool? ?? true,
        devOtp: json['devOtp'] as String?,
      );
}

class LoginOptionsResponse {
  final bool googleEnabled;
  final String? googleClientId;

  LoginOptionsResponse({required this.googleEnabled, this.googleClientId});

  factory LoginOptionsResponse.fromJson(Map<String, dynamic> json) =>
      LoginOptionsResponse(
        googleEnabled: json['googleEnabled'] as bool? ?? false,
        googleClientId: json['googleClientId'] as String?,
      );
}

class UserProfile {
  final int userId;
  final String email;
  final String fullName;
  final String? phone;
  final String role;

  UserProfile({
    required this.userId,
    required this.email,
    required this.fullName,
    required this.role,
    this.phone,
  });

  factory UserProfile.fromJson(Map<String, dynamic> json) => UserProfile(
    userId: json['userId'] as int,
    email: json['email'] as String,
    fullName: json['fullName'] as String,
    phone: json['phone'] as String?,
    role: json['role'] as String,
  );
}

class VehicleType {
  final int typeId;
  final String typeName;
  final int seatCapacity;
  final double pricePerDay;
  final double pricePerKm;
  final String? description;
  final String? imageUrl;

  VehicleType({
    required this.typeId,
    required this.typeName,
    required this.seatCapacity,
    required this.pricePerDay,
    required this.pricePerKm,
    this.description,
    this.imageUrl,
  });

  factory VehicleType.fromJson(Map<String, dynamic> json) => VehicleType(
    typeId: json['typeId'] as int,
    typeName: json['typeName'] as String,
    seatCapacity: json['seatCapacity'] as int,
    pricePerDay: (json['pricePerDay'] as num).toDouble(),
    pricePerKm: (json['pricePerKm'] as num).toDouble(),
    description: json['description'] as String?,
    imageUrl: json['imageUrl'] as String?,
  );
}

class Vehicle {
  final int vehicleId;
  final int typeId;
  final String licensePlate;
  final String brand;
  final String model;
  final String status;

  Vehicle({
    required this.vehicleId,
    required this.typeId,
    required this.licensePlate,
    required this.brand,
    required this.model,
    required this.status,
  });

  factory Vehicle.fromJson(Map<String, dynamic> json) => Vehicle(
    vehicleId: json['vehicleId'] as int,
    typeId: json['typeId'] as int,
    licensePlate: json['licensePlate'] as String,
    brand: json['brand'] as String,
    model: json['model'] as String,
    status: json['status'] as String,
  );

  String get label => '$licensePlate · $brand $model';
}

class DriverOption {
  final int driverId;
  final String fullName;
  final String? phone;
  final double averageRating;
  final int totalTrips;
  final String licenseNumber;
  final String availabilityStatus;
  final bool canSelect;

  DriverOption({
    required this.driverId,
    required this.fullName,
    this.phone,
    required this.averageRating,
    required this.totalTrips,
    required this.licenseNumber,
    required this.availabilityStatus,
    required this.canSelect,
  });

  factory DriverOption.fromJson(Map<String, dynamic> json) => DriverOption(
    driverId: json['driverId'] as int,
    fullName: json['fullName'] as String? ?? 'Tài xế',
    phone: json['phone'] as String?,
    averageRating: (json['averageRating'] as num?)?.toDouble() ?? 0,
    totalTrips: json['totalTrips'] as int? ?? 0,
    licenseNumber: json['licenseNumber'] as String? ?? '',
    availabilityStatus: json['availabilityStatus'] as String? ?? '',
    canSelect: json['canSelect'] as bool? ?? true,
  );
}

class DriverBusyPeriod {
  final DateTime startDate;
  final DateTime endDate;
  final String label;

  DriverBusyPeriod({
    required this.startDate,
    required this.endDate,
    required this.label,
  });

  factory DriverBusyPeriod.fromJson(Map<String, dynamic> json) =>
      DriverBusyPeriod(
        startDate: DateTime.parse(json['startDate'] as String),
        endDate: DateTime.parse(json['endDate'] as String),
        label: json['label'] as String? ?? 'Đã có lịch',
      );
}

class DriverSchedule {
  final int driverId;
  final String fullName;
  final double averageRating;
  final int totalTrips;
  final List<DriverBusyPeriod> busy;

  DriverSchedule({
    required this.driverId,
    required this.fullName,
    required this.averageRating,
    required this.totalTrips,
    required this.busy,
  });

  factory DriverSchedule.fromJson(Map<String, dynamic> json) => DriverSchedule(
    driverId: json['driverId'] as int,
    fullName: json['fullName'] as String? ?? 'Tài xế',
    averageRating: (json['averageRating'] as num?)?.toDouble() ?? 0,
    totalTrips: json['totalTrips'] as int? ?? 0,
    busy: (json['busy'] as List<dynamic>? ?? [])
        .map((e) => DriverBusyPeriod.fromJson(e as Map<String, dynamic>))
        .toList(),
  );
}

class VehicleTypeRecommendation {
  final int vehicleTypeId;
  final String typeName;
  final double score;
  final double avgRating;
  final double pricePerDay;
  final int availableCount;

  VehicleTypeRecommendation({
    required this.vehicleTypeId,
    required this.typeName,
    required this.score,
    required this.avgRating,
    required this.pricePerDay,
    required this.availableCount,
  });

  factory VehicleTypeRecommendation.fromJson(Map<String, dynamic> json) =>
      VehicleTypeRecommendation(
        vehicleTypeId: json['vehicleTypeId'] as int,
        typeName: json['typeName'] as String,
        score: (json['score'] as num).toDouble(),
        avgRating: (json['avgRating'] as num).toDouble(),
        pricePerDay: (json['pricePerDay'] as num).toDouble(),
        availableCount: json['availableCount'] as int,
      );

  VehicleType toVehicleType() => VehicleType(
    typeId: vehicleTypeId,
    typeName: typeName,
    seatCapacity: 0,
    pricePerDay: pricePerDay,
    pricePerKm: 0,
  );
}

class BookingQuote {
  final int vehicleTypeId;
  final String vehicleTypeName;
  final String rentalMode;
  final DateTime startDate;
  final DateTime endDate;
  final double quotedPricePerDay;
  final double quotedPricePerKm;
  final int quotedDays;
  final double estimatedDistance;
  final double rentalAmount;
  final double distanceAmount;
  final double totalAmount;
  final double driverAmount;
  final double includedKm;
  final double extraKm;
  final double extraKmPrice;
  final double depositAmount;

  BookingQuote({
    required this.vehicleTypeId,
    required this.vehicleTypeName,
    required this.rentalMode,
    required this.startDate,
    required this.endDate,
    required this.quotedPricePerDay,
    required this.quotedPricePerKm,
    required this.quotedDays,
    required this.estimatedDistance,
    required this.rentalAmount,
    required this.distanceAmount,
    required this.totalAmount,
    this.driverAmount = 0,
    this.includedKm = 0,
    this.extraKm = 0,
    this.extraKmPrice = 0,
    this.depositAmount = 0,
  });

  factory BookingQuote.fromJson(Map<String, dynamic> json) => BookingQuote(
    vehicleTypeId: json['vehicleTypeId'] as int,
    vehicleTypeName: json['vehicleTypeName'] as String,
    rentalMode: json['rentalMode'] as String,
    startDate: DateTime.parse(json['startDate'] as String),
    endDate: DateTime.parse(json['endDate'] as String),
    quotedPricePerDay: (json['quotedPricePerDay'] as num).toDouble(),
    quotedPricePerKm: (json['quotedPricePerKm'] as num).toDouble(),
    quotedDays: json['quotedDays'] as int,
    estimatedDistance: (json['estimatedDistance'] as num).toDouble(),
    rentalAmount: (json['rentalAmount'] as num).toDouble(),
    distanceAmount: (json['distanceAmount'] as num).toDouble(),
    totalAmount: (json['totalAmount'] as num).toDouble(),
    driverAmount: (json['driverAmount'] as num?)?.toDouble() ?? 0,
    includedKm: (json['includedKm'] as num?)?.toDouble() ?? 0,
    extraKm: (json['extraKm'] as num?)?.toDouble() ?? 0,
    extraKmPrice: (json['extraKmPrice'] as num?)?.toDouble() ?? 0,
    depositAmount: (json['depositAmount'] as num?)?.toDouble() ?? 0,
  );
}

class AssignedVehicle {
  final int vehicleId;
  final String licensePlate;
  final String brand;
  final String model;
  final String status;

  AssignedVehicle({
    required this.vehicleId,
    required this.licensePlate,
    required this.brand,
    required this.model,
    required this.status,
  });

  factory AssignedVehicle.fromJson(Map<String, dynamic> json) =>
      AssignedVehicle(
        vehicleId: json['vehicleId'] as int,
        licensePlate: json['licensePlate'] as String,
        brand: json['brand'] as String,
        model: json['model'] as String,
        status: json['status'] as String,
      );
}

class BookingFee {
  final int feeId;
  final String feeType;
  final String? description;
  final double amount;
  final DateTime createdAt;

  BookingFee({
    required this.feeId,
    required this.feeType,
    required this.amount,
    required this.createdAt,
    this.description,
  });

  bool get isIncludedInBase => feeType == 'ExtraKm';

  factory BookingFee.fromJson(Map<String, dynamic> json) => BookingFee(
    feeId: json['feeId'] as int,
    feeType: json['feeType'] as String? ?? '',
    description: json['description'] as String?,
    amount: (json['amount'] as num?)?.toDouble() ?? 0,
    createdAt: DateTime.parse(json['createdAt'] as String),
  );
}

class VehicleInspection {
  final int inspectionId;
  final int bookingId;
  final int vehicleId;
  final String inspectionType;
  final DateTime actualAt;
  final double? odometerKm;
  final double? fuelLevel;
  final String? condition;
  final String? exteriorCondition;
  final String? technicalCondition;
  final String? notes;
  final DateTime createdAt;

  VehicleInspection({
    required this.inspectionId,
    required this.bookingId,
    required this.vehicleId,
    required this.inspectionType,
    required this.actualAt,
    required this.createdAt,
    this.odometerKm,
    this.fuelLevel,
    this.condition,
    this.exteriorCondition,
    this.technicalCondition,
    this.notes,
  });

  factory VehicleInspection.fromJson(Map<String, dynamic> json) =>
      VehicleInspection(
        inspectionId: json['inspectionId'] as int,
        bookingId: json['bookingId'] as int,
        vehicleId: json['vehicleId'] as int,
        inspectionType: json['inspectionType'] as String? ?? '',
        actualAt: DateTime.parse(json['actualAt'] as String),
        odometerKm: (json['odometerKm'] as num?)?.toDouble(),
        fuelLevel: (json['fuelLevel'] as num?)?.toDouble(),
        condition: json['condition'] as String?,
        exteriorCondition: json['exteriorCondition'] as String?,
        technicalCondition: json['technicalCondition'] as String?,
        notes: json['notes'] as String?,
        createdAt: DateTime.parse(json['createdAt'] as String),
      );
}

class Booking {
  final int bookingId;
  final int? customerId;
  final String customerName;
  final int vehicleTypeId;
  final String vehicleTypeName;
  final String pickupAddress;
  final String dropoffAddress;
  final DateTime startDate;
  final DateTime endDate;
  final double? estimatedDistance;
  final double totalAmount;
  final String status;
  final String? notes;
  final String rentalMode;
  final TripAssignment? assignment;
  final AssignedVehicle? assignedVehicle;
  final double? quotedDepositAmount;
  final double? quotedPricePerDay;
  final double? quotedPricePerKm;
  final int? quotedDays;
  final double? quotedDriverFeePerDay;
  final double? quotedSelfDriveIncludedKmPerDay;
  final double? quotedSelfDriveExtraKmPrice;
  final double? finalAmount;
  final List<BookingFee> fees;
  final double? finalBaseAmount;
  final double? totalFees;

  /// Sum of paid payments (deposit + settlement balance) — server field paidAmount.
  final double paidAmount;
  final List<VehicleInspection> inspections;
  final String? cancellationReason;

  /// Same formula as the web booking page ("Chi phí sau khi trả xe", C8): total after return = finalAmount
  /// (quote + fees written at return + settlement fees); positive = still to pay, negative = refund, 0 = settled.
  /// Null before the return.
  double? get owedAfterReturn => finalAmount == null ? null : finalAmount! - paidAmount;

  Booking({
    required this.bookingId,
    required this.customerName,
    required this.vehicleTypeId,
    required this.vehicleTypeName,
    required this.pickupAddress,
    required this.dropoffAddress,
    required this.startDate,
    required this.endDate,
    required this.totalAmount,
    required this.status,
    this.customerId,
    this.estimatedDistance,
    this.notes,
    this.rentalMode = 'WithDriver',
    this.assignment,
    this.assignedVehicle,
    this.quotedDepositAmount,
    this.quotedPricePerDay,
    this.quotedPricePerKm,
    this.quotedDays,
    this.quotedDriverFeePerDay,
    this.quotedSelfDriveIncludedKmPerDay,
    this.quotedSelfDriveExtraKmPrice,
    this.finalAmount,
    this.fees = const [],
    this.finalBaseAmount,
    this.totalFees,
    this.paidAmount = 0,
    this.inspections = const [],
    this.cancellationReason,
  });

  bool get isSelfDrive => rentalMode == 'SelfDrive';

  bool get hasPriceSnapshot =>
      quotedPricePerDay != null ||
      quotedPricePerKm != null ||
      quotedDays != null ||
      quotedDriverFeePerDay != null ||
      quotedSelfDriveIncludedKmPerDay != null ||
      quotedSelfDriveExtraKmPrice != null ||
      quotedDepositAmount != null;

  factory Booking.fromJson(Map<String, dynamic> json) => Booking(
    bookingId: json['bookingId'] as int,
    customerId: json['customerId'] as int?,
    customerName: json['customerName'] as String,
    vehicleTypeId: json['vehicleTypeId'] as int? ?? 0,
    vehicleTypeName: json['vehicleTypeName'] as String,
    pickupAddress: json['pickupAddress'] as String,
    dropoffAddress: json['dropoffAddress'] as String,
    startDate: DateTime.parse(json['startDate'] as String),
    endDate: DateTime.parse(json['endDate'] as String),
    estimatedDistance: (json['estimatedDistance'] as num?)?.toDouble(),
    totalAmount: (json['totalAmount'] as num).toDouble(),
    status: json['status'] as String,
    notes: json['notes'] as String?,
    rentalMode: json['rentalMode'] as String? ?? 'WithDriver',
    assignment: json['assignment'] != null
        ? TripAssignment.fromJson(json['assignment'] as Map<String, dynamic>)
        : null,
    assignedVehicle: json['assignedVehicle'] != null
        ? AssignedVehicle.fromJson(
            json['assignedVehicle'] as Map<String, dynamic>,
          )
        : null,
    quotedDepositAmount: (json['quotedDepositAmount'] as num?)?.toDouble(),
    quotedPricePerDay: (json['quotedPricePerDay'] as num?)?.toDouble(),
    quotedPricePerKm: (json['quotedPricePerKm'] as num?)?.toDouble(),
    quotedDays: json['quotedDays'] as int?,
    quotedDriverFeePerDay: (json['quotedDriverFeePerDay'] as num?)?.toDouble(),
    quotedSelfDriveIncludedKmPerDay:
        (json['quotedSelfDriveIncludedKmPerDay'] as num?)?.toDouble(),
    quotedSelfDriveExtraKmPrice: (json['quotedSelfDriveExtraKmPrice'] as num?)
        ?.toDouble(),
    finalAmount: (json['finalAmount'] as num?)?.toDouble(),
    fees: _parseFees(json['fees']),
    finalBaseAmount: (json['finalBaseAmount'] as num?)?.toDouble(),
    totalFees: (json['totalFees'] as num?)?.toDouble(),
    paidAmount: (json['paidAmount'] as num?)?.toDouble() ?? 0,
    inspections: _parseInspections(json['inspections']),
    cancellationReason: json['cancellationReason'] as String?,
  );

  static List<BookingFee> _parseFees(dynamic raw) {
    if (raw is! List) return const [];
    return raw
        .map((e) => BookingFee.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  static List<VehicleInspection> _parseInspections(dynamic raw) {
    if (raw is! List) return const [];
    return raw
        .map((e) => VehicleInspection.fromJson(e as Map<String, dynamic>))
        .toList();
  }
}

class Payment {
  final int paymentId;
  final int bookingId;
  final String? paymentType;
  final double amount;
  final String method;
  final String status;
  final String? transactionRef;
  final DateTime? paidAt;
  final DateTime createdAt;

  Payment({
    required this.paymentId,
    required this.bookingId,
    required this.amount,
    required this.method,
    required this.status,
    required this.createdAt,
    this.paymentType,
    this.transactionRef,
    this.paidAt,
  });

  bool get isDeposit => paymentType == 'Deposit';

  bool get blocksNewDeposit =>
      isDeposit && (status == 'Pending' || status == 'Paid');

  factory Payment.fromJson(Map<String, dynamic> json) => Payment(
    paymentId: json['paymentId'] as int,
    bookingId: json['bookingId'] as int,
    paymentType: json['paymentType'] as String?,
    amount: (json['amount'] as num).toDouble(),
    method: json['method'] as String,
    status: json['status'] as String,
    transactionRef: json['transactionRef'] as String?,
    paidAt: json['paidAt'] == null
        ? null
        : DateTime.parse(json['paidAt'] as String),
    createdAt: DateTime.parse(json['createdAt'] as String),
  );

  /// Body for POST /api/payments. Never includes amount.
  static Map<String, dynamic> depositCreateBody({
    required int bookingId,
    required String method,
    String? transactionRef,
  }) {
    final body = <String, dynamic>{
      'bookingId': bookingId,
      'paymentType': 'Deposit',
      'method': method,
    };
    final ref = transactionRef?.trim();
    if (ref != null && ref.isNotEmpty) {
      body['transactionRef'] = ref;
    }
    return body;
  }
}

class RentalContract {
  final int contractId;
  final int bookingId;
  final String contractNumber;
  final String status;
  final int customerId;
  final String customerName;
  final String vehicleTypeName;
  final String rentalMode;
  final String pickupAddress;
  final String dropoffAddress;
  final DateTime startDate;
  final DateTime endDate;
  final double totalAmount;
  final double? depositAmount;
  final DateTime createdAt;
  final DateTime? signedAt;

  RentalContract({
    required this.contractId,
    required this.bookingId,
    required this.contractNumber,
    required this.status,
    required this.customerId,
    required this.customerName,
    required this.vehicleTypeName,
    required this.rentalMode,
    required this.pickupAddress,
    required this.dropoffAddress,
    required this.startDate,
    required this.endDate,
    required this.totalAmount,
    required this.createdAt,
    this.depositAmount,
    this.signedAt,
  });

  bool get canSign => status == 'Issued';

  factory RentalContract.fromJson(Map<String, dynamic> json) => RentalContract(
    contractId: json['contractId'] as int,
    bookingId: json['bookingId'] as int,
    contractNumber: json['contractNumber'] as String,
    status: json['status'] as String,
    customerId: json['customerId'] as int,
    customerName: json['customerName'] as String,
    vehicleTypeName: json['vehicleTypeName'] as String,
    rentalMode: json['rentalMode'] as String,
    pickupAddress: json['pickupAddress'] as String,
    dropoffAddress: json['dropoffAddress'] as String,
    startDate: DateTime.parse(json['startDate'] as String),
    endDate: DateTime.parse(json['endDate'] as String),
    totalAmount: (json['totalAmount'] as num).toDouble(),
    depositAmount: (json['depositAmount'] as num?)?.toDouble(),
    createdAt: DateTime.parse(json['createdAt'] as String),
    signedAt: json['signedAt'] == null
        ? null
        : DateTime.parse(json['signedAt'] as String),
  );
}

class InvoiceDocument {
  final String kind;
  final String number;
  final String title;
  final DateTime issuedAt;
  final String html;

  InvoiceDocument({
    required this.kind,
    required this.number,
    required this.title,
    required this.issuedAt,
    required this.html,
  });

  factory InvoiceDocument.fromJson(Map<String, dynamic> json) =>
      InvoiceDocument(
        kind: json['kind'] as String? ?? '',
        number: json['number'] as String? ?? '',
        title: json['title'] as String? ?? 'Hóa đơn',
        issuedAt: DateTime.parse(json['issuedAt'] as String),
        html: json['html'] as String? ?? '',
      );
}

class CustomerNotification {
  final int notificationId;
  final String title;
  final String message;
  final String? type;
  final bool isRead;
  final DateTime createdAt;
  final int? bookingId;

  CustomerNotification({
    required this.notificationId,
    required this.title,
    required this.message,
    required this.isRead,
    required this.createdAt,
    this.type,
    this.bookingId,
  });

  factory CustomerNotification.fromJson(Map<String, dynamic> json) =>
      CustomerNotification(
        notificationId: json['notificationId'] as int,
        title: json['title'] as String? ?? 'Thông báo',
        message: json['message'] as String? ?? '',
        type: json['type'] as String?,
        isRead: json['isRead'] as bool? ?? false,
        createdAt: DateTime.parse(json['createdAt'] as String),
        bookingId: json['bookingId'] as int?,
      );
}

class ChatbotVehicle {
  final int vehicleId;
  final String name;
  final String? typeName;
  final int? seats;
  final String? licensePlate;
  final int? days;
  final double? totalAmount;

  ChatbotVehicle({
    required this.vehicleId,
    required this.name,
    this.typeName,
    this.seats,
    this.licensePlate,
    this.days,
    this.totalAmount,
  });

  factory ChatbotVehicle.fromJson(Map<String, dynamic> json) => ChatbotVehicle(
    vehicleId: json['vehicleId'] as int,
    name: json['name'] as String? ?? 'Xe',
    typeName: json['typeName'] as String?,
    seats: json['seats'] as int?,
    licensePlate: json['licensePlate'] as String?,
    days: json['days'] as int?,
    totalAmount: (json['totalAmount'] as num?)?.toDouble(),
  );
}

class ChatbotLink {
  final String text;
  final String url;

  ChatbotLink({required this.text, required this.url});

  factory ChatbotLink.fromJson(Map<String, dynamic> json) => ChatbotLink(
    text: json['text'] as String? ?? 'Mở liên kết',
    url: json['url'] as String? ?? '/',
  );
}

class ChatbotReply {
  final String kind;
  final String reply;
  final List<ChatbotVehicle> vehicles;
  final List<ChatbotLink> links;
  final DateTime? start;
  final DateTime? end;
  final String? rentalMode;

  ChatbotReply({
    required this.kind,
    required this.reply,
    required this.vehicles,
    required this.links,
    this.start,
    this.end,
    this.rentalMode,
  });

  factory ChatbotReply.fromJson(Map<String, dynamic> json) => ChatbotReply(
    kind: json['kind'] as String? ?? '',
    reply: json['reply'] as String? ?? '',
    vehicles: (json['vehicles'] as List<dynamic>? ?? [])
        .map((e) => ChatbotVehicle.fromJson(e as Map<String, dynamic>))
        .toList(),
    links: (json['links'] as List<dynamic>? ?? [])
        .map((e) => ChatbotLink.fromJson(e as Map<String, dynamic>))
        .toList(),
    start: (json['search'] as Map<String, dynamic>?)?['start'] == null
        ? null
        : DateTime.parse(
            (json['search'] as Map<String, dynamic>)['start'] as String,
          ),
    end: (json['search'] as Map<String, dynamic>?)?['end'] == null
        ? null
        : DateTime.parse(
            (json['search'] as Map<String, dynamic>)['end'] as String,
          ),
    rentalMode:
        (json['search'] as Map<String, dynamic>?)?['rentalMode'] as String?,
  );
}

class TripAssignment {
  final int assignmentId;
  final String driverName;
  final String? driverPhone;
  final String licensePlate;
  final String status;

  TripAssignment({
    required this.assignmentId,
    required this.driverName,
    this.driverPhone,
    required this.licensePlate,
    required this.status,
  });

  factory TripAssignment.fromJson(Map<String, dynamic> json) => TripAssignment(
    assignmentId: json['assignmentId'] as int,
    driverName: json['driverName'] as String,
    driverPhone: json['driverPhone'] as String?,
    licensePlate: json['licensePlate'] as String,
    status: json['status'] as String,
  );
}

class DriverBooking extends Booking {
  DriverBooking({
    required super.bookingId,
    required super.customerName,
    required super.vehicleTypeId,
    required super.vehicleTypeName,
    required super.pickupAddress,
    required super.dropoffAddress,
    required super.startDate,
    required super.endDate,
    required super.totalAmount,
    required super.status,
    super.notes,
    super.assignment,
    super.rentalMode,
    super.estimatedDistance,
    super.assignedVehicle,
    super.quotedDepositAmount,
  });

  factory DriverBooking.fromJson(Map<String, dynamic> json) => DriverBooking(
    bookingId: json['bookingId'] as int,
    customerName: json['customerName'] as String,
    vehicleTypeId: json['vehicleTypeId'] as int? ?? 0,
    vehicleTypeName: json['vehicleTypeName'] as String,
    pickupAddress: json['pickupAddress'] as String,
    dropoffAddress: json['dropoffAddress'] as String,
    startDate: DateTime.parse(json['startDate'] as String),
    endDate: DateTime.parse(json['endDate'] as String),
    totalAmount: (json['totalAmount'] as num).toDouble(),
    status: json['status'] as String,
    notes: json['notes'] as String?,
    rentalMode: json['rentalMode'] as String? ?? 'WithDriver',
    estimatedDistance: (json['estimatedDistance'] as num?)?.toDouble(),
    assignment: json['assignment'] != null
        ? TripAssignment.fromJson(json['assignment'] as Map<String, dynamic>)
        : null,
    assignedVehicle: json['assignedVehicle'] != null
        ? AssignedVehicle.fromJson(
            json['assignedVehicle'] as Map<String, dynamic>,
          )
        : null,
    quotedDepositAmount: (json['quotedDepositAmount'] as num?)?.toDouble(),
  );

  int? get assignmentId => assignment?.assignmentId;
}

/// One photo of the licence and its review (plan1.md Phần F).
class UserDocument {
  final int userDocumentId;
  final String documentType;
  final String status;
  final String? rejectReason;

  const UserDocument({
    required this.userDocumentId,
    required this.documentType,
    required this.status,
    this.rejectReason,
  });

  factory UserDocument.fromJson(Map<String, dynamic> json) => UserDocument(
    userDocumentId: json['userDocumentId'] as int? ?? 0,
    documentType: json['documentType'] as String? ?? '',
    status: json['status'] as String? ?? '',
    rejectReason: json['rejectReason'] as String?,
  );
}

class LicenseClassOption {
  final String code;
  final String label;
  final int maxSeats;

  const LicenseClassOption({
    required this.code,
    required this.label,
    required this.maxSeats,
  });

  factory LicenseClassOption.fromJson(Map<String, dynamic> json) =>
      LicenseClassOption(
        code: json['code'] as String? ?? '',
        label: json['label'] as String? ?? '',
        maxSeats: json['maxSeats'] as int? ?? 0,
      );
}

/// Whether the customer's licence may drive a vehicle type self-drive (plan1.md Phần E).
class SelfDriveTypeEligibility {
  final int typeId;
  final String typeName;
  final int seatCapacity;
  final String minLicenseClass;
  final bool canDrive;
  final String? reason;

  const SelfDriveTypeEligibility({
    required this.typeId,
    required this.typeName,
    required this.seatCapacity,
    required this.minLicenseClass,
    required this.canDrive,
    this.reason,
  });

  factory SelfDriveTypeEligibility.fromJson(Map<String, dynamic> json) =>
      SelfDriveTypeEligibility(
        typeId: json['typeId'] as int? ?? 0,
        typeName: json['typeName'] as String? ?? '',
        seatCapacity: json['seatCapacity'] as int? ?? 0,
        minLicenseClass: json['minLicenseClass'] as String? ?? '',
        canDrive: json['canDrive'] as bool? ?? false,
        reason: json['reason'] as String?,
      );
}

/// The customer's self-drive licence file. licenseStatus: None / Pending / Approved / Rejected.
class CustomerLicense {
  final String? licenseNumber;
  final String? licenseClass;
  final String? licenseClassLabel;
  final DateTime? licenseIssueDate;
  final DateTime? licenseExpiry;
  final String licenseStatus;
  final String photoStatus;
  final List<UserDocument> documents;
  final String? reviewedByName;
  final String? reviewNote;
  final bool licenseExpiringSoon;
  final bool licenseExpired;
  final List<SelfDriveTypeEligibility> vehicleTypes;

  /// Phase 9: every licence of the customer (B, D1…); each is reviewed on its own.
  final List<PersonLicense> licences;

  const CustomerLicense({
    required this.licenseStatus,
    required this.photoStatus,
    required this.documents,
    required this.vehicleTypes,
    this.licences = const [],
    this.licenseNumber,
    this.licenseClass,
    this.licenseClassLabel,
    this.licenseIssueDate,
    this.licenseExpiry,
    this.reviewedByName,
    this.reviewNote,
    this.licenseExpiringSoon = false,
    this.licenseExpired = false,
  });

  bool get isDeclared => licenseStatus != 'None';

  UserDocument? documentOf(String type) {
    for (final d in documents) {
      if (d.documentType == type) return d;
    }
    return null;
  }

  SelfDriveTypeEligibility? typeOf(int typeId) {
    for (final t in vehicleTypes) {
      if (t.typeId == typeId) return t;
    }
    return null;
  }

  factory CustomerLicense.fromJson(Map<String, dynamic> json) =>
      CustomerLicense(
        licenseNumber: json['licenseNumber'] as String?,
        licenseClass: json['licenseClass'] as String?,
        licenseClassLabel: json['licenseClassLabel'] as String?,
        licenseIssueDate: DateTime.tryParse(
          json['licenseIssueDate']?.toString() ?? '',
        ),
        licenseExpiry: DateTime.tryParse(
          json['licenseExpiry']?.toString() ?? '',
        ),
        licenseStatus: json['licenseStatus'] as String? ?? 'None',
        photoStatus: json['photoStatus'] as String? ?? 'Missing',
        documents: (json['documents'] as List? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(UserDocument.fromJson)
            .toList(),
        reviewedByName: json['reviewedByName'] as String?,
        reviewNote: json['reviewNote'] as String?,
        licenseExpiringSoon: json['licenseExpiringSoon'] as bool? ?? false,
        licenseExpired: json['licenseExpired'] as bool? ?? false,
        vehicleTypes: (json['vehicleTypes'] as List? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(SelfDriveTypeEligibility.fromJson)
            .toList(),
        licences: (json['licences'] as List? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(PersonLicense.fromJson)
            .toList(),
      );
}

/// Phase 9: one driving licence of a person; status Pending / Approved / Rejected.
class PersonLicense {
  final int licenseId;
  final String number;
  final String licenseClass;
  final String classLabel;
  final DateTime? issueDate;
  final DateTime? expiry;
  final String status;
  final String photoStatus;
  final List<UserDocument> documents;
  final String? reviewedByName;
  final String? reviewNote;
  final bool isPrimary;
  final bool expiringSoon;
  final bool expired;

  const PersonLicense({
    required this.licenseId,
    required this.number,
    required this.licenseClass,
    required this.classLabel,
    required this.status,
    required this.photoStatus,
    required this.documents,
    this.issueDate,
    this.expiry,
    this.reviewedByName,
    this.reviewNote,
    this.isPrimary = false,
    this.expiringSoon = false,
    this.expired = false,
  });

  UserDocument? documentOf(String type) {
    for (final d in documents) {
      if (d.documentType == type) return d;
    }
    return null;
  }

  factory PersonLicense.fromJson(Map<String, dynamic> json) => PersonLicense(
    licenseId: json['licenseId'] as int? ?? 0,
    number: json['number'] as String? ?? '',
    licenseClass: json['class'] as String? ?? '',
    classLabel: json['classLabel'] as String? ?? '',
    issueDate: DateTime.tryParse(json['issueDate']?.toString() ?? ''),
    expiry: DateTime.tryParse(json['expiry']?.toString() ?? ''),
    status: json['status'] as String? ?? 'Pending',
    photoStatus: json['photoStatus'] as String? ?? 'Missing',
    documents: (json['documents'] as List? ?? const [])
        .whereType<Map<String, dynamic>>()
        .map(UserDocument.fromJson)
        .toList(),
    reviewedByName: json['reviewedByName'] as String?,
    reviewNote: json['reviewNote'] as String?,
    isPrimary: json['isPrimary'] as bool? ?? false,
    expiringSoon: json['expiringSoon'] as bool? ?? false,
    expired: json['expired'] as bool? ?? false,
  );
}

/// One "Phụ lục đổi xe" entry (plan1.md Phần I): the dispatcher replaced the car of the booking.
class VehicleChange {
  final int vehicleChangeId;
  final String oldVehicle;
  final String newVehicle;
  final String oldTypeName;
  final String newTypeName;
  final String reason;
  final String? note;
  final bool duringTrip;
  final double? oldOdometerKm;
  final double? oldFuelLevel;
  final double? newOdometerKm;
  final double? newFuelLevel;
  final int remainingDays;
  final double priceDifference;
  final bool customerAgreed;
  final String? approvedByName;
  final DateTime createdAt;

  const VehicleChange({
    required this.vehicleChangeId,
    required this.oldVehicle,
    required this.newVehicle,
    required this.oldTypeName,
    required this.newTypeName,
    required this.reason,
    required this.duringTrip,
    required this.remainingDays,
    required this.priceDifference,
    required this.customerAgreed,
    required this.createdAt,
    this.note,
    this.oldOdometerKm,
    this.oldFuelLevel,
    this.newOdometerKm,
    this.newFuelLevel,
    this.approvedByName,
  });

  String get reasonLabel => switch (reason) {
    'Breakdown' => 'Xe gặp sự cố kỹ thuật',
    'NeedChange' => 'Khách hàng thay đổi nhu cầu',
    _ => reason,
  };

  static double? _num(dynamic v) => v == null ? null : (v as num).toDouble();

  factory VehicleChange.fromJson(Map<String, dynamic> json) {
    final created = json['createdAt'] as String?;
    return VehicleChange(
      vehicleChangeId: json['vehicleChangeId'] as int? ?? 0,
      oldVehicle: json['oldVehicle'] as String? ?? '',
      newVehicle: json['newVehicle'] as String? ?? '',
      oldTypeName: json['oldTypeName'] as String? ?? '',
      newTypeName: json['newTypeName'] as String? ?? '',
      reason: json['reason'] as String? ?? '',
      note: json['note'] as String?,
      duringTrip: json['duringTrip'] as bool? ?? false,
      oldOdometerKm: _num(json['oldOdometerKm']),
      oldFuelLevel: _num(json['oldFuelLevel']),
      newOdometerKm: _num(json['newOdometerKm']),
      newFuelLevel: _num(json['newFuelLevel']),
      remainingDays: json['remainingDays'] as int? ?? 0,
      priceDifference: _num(json['priceDifference']) ?? 0,
      customerAgreed: json['customerAgreed'] as bool? ?? false,
      approvedByName: json['approvedByName'] as String?,
      // Backend stores UTC without a zone suffix.
      createdAt: created == null
          ? DateTime.now()
          : DateTime.parse(created.endsWith('Z') ? created : '${created}Z'),
    );
  }
}

/// A car in the customer's "Xe yêu thích" (GET /api/favorites returns VehicleResponse rows).
class FavoriteVehicle {
  final int vehicleId;
  final int typeId;
  final String typeName;
  final String licensePlate;
  final String brand;
  final String model;
  final int year;
  final String? color;
  final String status;
  final int seatCapacity;
  final double pricePerDay;
  final String? primaryImageUrl;

  const FavoriteVehicle({
    required this.vehicleId,
    required this.typeId,
    required this.typeName,
    required this.licensePlate,
    required this.brand,
    required this.model,
    required this.year,
    required this.status,
    required this.seatCapacity,
    required this.pricePerDay,
    this.color,
    this.primaryImageUrl,
  });

  String get title => '$brand $model'.trim();

  factory FavoriteVehicle.fromJson(Map<String, dynamic> json) =>
      FavoriteVehicle(
        vehicleId: json['vehicleId'] as int? ?? 0,
        typeId: json['typeId'] as int? ?? 0,
        typeName: json['typeName'] as String? ?? '',
        licensePlate: json['licensePlate'] as String? ?? '',
        brand: json['brand'] as String? ?? '',
        model: json['model'] as String? ?? '',
        year: json['year'] as int? ?? 0,
        color: json['color'] as String?,
        status: json['status'] as String? ?? '',
        seatCapacity: json['seatCapacity'] as int? ?? 0,
        pricePerDay: (json['pricePerDay'] as num?)?.toDouble() ?? 0,
        primaryImageUrl: json['primaryImageUrl'] as String?,
      );
}
