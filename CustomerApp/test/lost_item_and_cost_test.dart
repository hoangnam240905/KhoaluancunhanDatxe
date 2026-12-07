import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:customer_app/models/models.dart';
import 'package:customer_app/screens/booking_detail_screen.dart';
import 'package:customer_app/services/api_service.dart';
import 'package:customer_app/theme/app_theme.dart';

/// C8 on the customer app (plan 2026-12-07 part 2): "Báo thất lạc đồ" + "Chi phí sau khi trả xe".
/// Numbers are the C8 demo case (booking #34): 800.000 + 320.000 late + 90.000 fuel + 500.000 damage = 1.710.000.
Booking _booking({
  required String status,
  double? finalAmount,
  double paid = 0,
  List<BookingFee> fees = const [],
}) => Booking(
  bookingId: 34,
  customerName: 'Lê Văn Khách',
  vehicleTypeId: 1,
  vehicleTypeName: '4 chỗ - Sedan',
  pickupAddress: 'Tân Sơn Nhất',
  dropoffAddress: 'Quận 1',
  startDate: DateTime(2026, 12, 6, 23, 45),
  endDate: DateTime(2026, 12, 7, 3, 45),
  totalAmount: 800000,
  status: status,
  rentalMode: 'SelfDrive',
  quotedDepositAmount: 400000,
  finalAmount: finalAmount,
  paidAmount: paid,
  fees: fees,
);

BookingFee _fee(int id, String type, double amount, String text) => BookingFee(
  feeId: id,
  feeType: type,
  amount: amount,
  createdAt: DateTime(2026, 12, 7),
  description: text,
);

final _demoFees = [
  _fee(1, 'LateFee', 320000, 'Phí trả trễ 4 giờ × 80.000đ/giờ'),
  _fee(2, 'Fuel', 90000, 'Phí nhiên liệu: thiếu 30% → 3 × 30.000đ'),
  _fee(3, 'Damage', 500000, 'Hư hỏng khi quyết toán'),
];

Future<void> _pump(WidgetTester tester, Booking booking) async {
  tester.view.physicalSize = const Size(1200, 9000);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(
    MaterialApp(
      theme: AppTheme.light,
      home: BookingDetailScreen(api: ApiService(), booking: booking),
    ),
  );
  await tester.pump();
  await tester.pump(const Duration(milliseconds: 500));
}

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  group('owedAfterReturn (same formula as the web page)', () {
    test('settled C8 demo → 0', () {
      final b = Booking.fromJson({
        'bookingId': 34,
        'customerName': 'A',
        'vehicleTypeId': 1,
        'vehicleTypeName': 'Sedan',
        'pickupAddress': 'A',
        'dropoffAddress': 'B',
        'startDate': '2026-12-06T23:45:00',
        'endDate': '2026-12-07T03:45:00',
        'totalAmount': 800000,
        'status': 'Completed',
        'finalAmount': 1710000,
        'paidAmount': 1710000,
      });
      expect(b.paidAmount, 1710000);
      expect(b.owedAfterReturn, 0);
    });

    test('before settlement → still to pay; before return → null', () {
      expect(_booking(status: 'Completed', finalAmount: 1710000, paid: 400000).owedAfterReturn, 1310000);
      expect(_booking(status: 'Completed', finalAmount: 300000, paid: 400000).owedAfterReturn, -100000);
      expect(_booking(status: 'InProgress').owedAfterReturn, isNull);
    });
  });

  testWidgets('completed C8 demo shows each fee, total 1.710.000 and the lost-item button', (tester) async {
    await _pump(tester, _booking(status: 'Completed', finalAmount: 1710000, paid: 1710000, fees: _demoFees));

    expect(find.text('Chi phí sau khi trả xe'), findsOneWidget);
    expect(find.text('Tổng sau khi trả xe'), findsOneWidget);
    expect(find.textContaining('1.710.000'), findsWidgets);
    expect(find.text('Đã tất toán'), findsOneWidget);
    expect(find.textContaining('Phí trả trễ 4 giờ'), findsOneWidget);
    expect(find.text('Báo thất lạc đồ trên xe'), findsOneWidget);
    expect(find.byKey(const Key('lost-item-open')), findsOneWidget);
  });

  testWidgets('running trip has no lost-item button and no total', (tester) async {
    await _pump(tester, _booking(status: 'InProgress'));

    expect(find.byKey(const Key('lost-item-open')), findsNothing);
    expect(find.text('Tổng sau khi trả xe'), findsNothing);
  });

  testWidgets('lost-item dialog refuses an empty description', (tester) async {
    await _pump(tester, _booking(status: 'Completed', finalAmount: 1710000, paid: 1710000, fees: _demoFees));

    await tester.tap(find.byKey(const Key('lost-item-open')));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 400));
    await tester.tap(find.byKey(const Key('lost-item-send')));
    await tester.pump();

    expect(find.text('Vui lòng mô tả món đồ bị thất lạc.'), findsOneWidget);
  });
}
