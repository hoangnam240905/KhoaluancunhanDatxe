import 'package:flutter/material.dart';

import '../theme/app_theme.dart';
import '../utils/complete_trip_fields.dart';

typedef CompleteTripSubmit =
    Future<String> Function({
      required double odometerKm,
      required double fuelLevel,
      String? exteriorCondition,
      String? technicalCondition,
      String? notes,
    });

/// C8: completing a trip can also report damage / belongings left in the car.
typedef CompleteTripReportSubmit =
    Future<String> Function({
      required double odometerKm,
      required double fuelLevel,
      String? exteriorCondition,
      String? technicalCondition,
      String? notes,
      List<String> damageItems,
      double? damageEstimate,
      String? damageNote,
      String? leftItems,
    });

/// Codes sent to the Backend (ReturnReportService) and their labels.
const Map<String, String> kDamageItems = {
  'Scratch': 'Trầy xước',
  'Dent': 'Móp / va quẹt',
  'FlatTyre': 'Thủng / hỏng lốp',
  'BrokenEquipment': 'Hỏng thiết bị',
  'Other': 'Khác',
};

/// Owns TextEditingControllers for the complete-trip form so they are
/// disposed in [State.dispose] after the route unmounts — not by the caller
/// while the dialog is still in the tree.
class CompleteTripDialog extends StatefulWidget {
  const CompleteTripDialog({
    super.key,
    required this.onSubmit,
    this.onSubmitReport,
    this.title = 'Hoàn thành chuyến',
    this.description =
        'Nhập số km, mức nhiên liệu và tình trạng xe khi kết thúc chuyến.',
    this.submitLabel = 'Hoàn thành',
    this.odometerLabel = 'Số km (bắt buộc)',
    this.fuelLabel = 'Nhiên liệu % (bắt buộc)',
    this.initialOdometer,
    this.initialFuel,
    this.initialExterior,
    this.initialTechnical,
    this.showServerTimeNote = true,
  });

  /// Pre-filled values (e.g. the dispatcher's pre-handover record the driver checks against the car).
  final double? initialOdometer;
  final double? initialFuel;
  final String? initialExterior;
  final String? initialTechnical;
  final bool showServerTimeNote;

  final String title;
  final String description;
  final String submitLabel;
  final String odometerLabel;
  final String fuelLabel;

  final CompleteTripSubmit onSubmit;

  /// When set, the dialog shows the damage / left-items section and submits through this callback.
  final CompleteTripReportSubmit? onSubmitReport;

  @override
  State<CompleteTripDialog> createState() => _CompleteTripDialogState();
}

class _CompleteTripDialogState extends State<CompleteTripDialog> {
  final _odo = TextEditingController();
  final _fuel = TextEditingController();
  final _exterior = TextEditingController();
  final _technical = TextEditingController();
  final _notes = TextEditingController();
  final _estimate = TextEditingController();
  final _damageNote = TextEditingController();
  final _leftItems = TextEditingController();
  final Set<String> _damage = {};
  bool _submitting = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    if (widget.initialOdometer != null) {
      _odo.text = widget.initialOdometer!.toStringAsFixed(0);
    }
    if (widget.initialFuel != null) {
      _fuel.text = widget.initialFuel!.toStringAsFixed(0);
    }
    _exterior.text = widget.initialExterior ?? '';
    _technical.text = widget.initialTechnical ?? '';
  }

  @override
  void dispose() {
    _odo.dispose();
    _fuel.dispose();
    _exterior.dispose();
    _technical.dispose();
    _notes.dispose();
    _estimate.dispose();
    _damageNote.dispose();
    _leftItems.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (_submitting) return;
    final parsed = CompleteTripFields.parse(_odo.text, _fuel.text);
    if (parsed.error != null) {
      setState(() => _error = parsed.error);
      return;
    }
    final fields = parsed.fields!;
    double? estimate;
    final estimateText = _estimate.text.replaceAll(RegExp(r'[.,\s]'), '');
    if (estimateText.isNotEmpty) {
      estimate = double.tryParse(estimateText);
      if (estimate == null || estimate < 0) {
        setState(() => _error = 'Ước tính bồi thường phải là số tiền không âm.');
        return;
      }
      if (estimate > 0 && _damage.isEmpty) {
        setState(() => _error = 'Chọn mục hư hỏng trước khi nhập ước tính.');
        return;
      }
    }
    setState(() {
      _submitting = true;
      _error = null;
    });
    try {
      final report = widget.onSubmitReport;
      final message = report != null
          ? await report(
              odometerKm: fields.odometerKm,
              fuelLevel: fields.fuelLevel,
              exteriorCondition: _exterior.text,
              technicalCondition: _technical.text,
              notes: _notes.text,
              damageItems: _damage.toList(),
              damageEstimate: estimate,
              damageNote: _damageNote.text,
              leftItems: _leftItems.text,
            )
          : await widget.onSubmit(
              odometerKm: fields.odometerKm,
              fuelLevel: fields.fuelLevel,
              exteriorCondition: _exterior.text,
              technicalCondition: _technical.text,
              notes: _notes.text,
            );
      if (!mounted) return;
      Navigator.of(context).pop(message);
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _submitting = false;
        _error = e.toString().replaceFirst('Exception: ', '');
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: !_submitting,
      child: AlertDialog(
        title: Text(widget.title),
        content: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(widget.description, style: TextStyle(fontSize: 13)),
              if (widget.showServerTimeNote) ...[
                const SizedBox(height: 8),
                Text(
                  'Thời điểm do máy chủ ghi UTC. Ứng dụng không tính giá chốt.',
                  style: TextStyle(
                    color: Theme.of(context).colorScheme.onSurfaceVariant,
                    fontSize: 12,
                  ),
                ),
              ],
              const SizedBox(height: 12),
              TextField(
                key: const Key('complete-odometer'),
                controller: _odo,
                enabled: !_submitting,
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                decoration: InputDecoration(labelText: widget.odometerLabel),
              ),
              TextField(
                key: const Key('complete-fuel'),
                controller: _fuel,
                enabled: !_submitting,
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                decoration: InputDecoration(labelText: widget.fuelLabel),
              ),
              TextField(
                key: const Key('complete-exterior'),
                controller: _exterior,
                enabled: !_submitting,
                maxLength: 100,
                decoration: const InputDecoration(
                  labelText: 'Tình trạng ngoại thất',
                ),
              ),
              TextField(
                key: const Key('complete-technical'),
                controller: _technical,
                enabled: !_submitting,
                maxLength: 100,
                decoration: const InputDecoration(
                  labelText: 'Tình trạng kỹ thuật',
                ),
              ),
              TextField(
                key: const Key('complete-notes'),
                controller: _notes,
                enabled: !_submitting,
                maxLength: 500,
                maxLines: 2,
                decoration: const InputDecoration(labelText: 'Ghi chú (notes)'),
              ),
              if (widget.onSubmitReport != null) ...[
                const SizedBox(height: 8),
                const Text(
                  'Hư hỏng phát hiện khi trả (nếu có)',
                  style: TextStyle(fontWeight: FontWeight.w600),
                ),
                Wrap(
                  spacing: 6,
                  children: [
                    for (final e in kDamageItems.entries)
                      FilterChip(
                        key: Key('damage-${e.key}'),
                        label: Text(e.value),
                        selected: _damage.contains(e.key),
                        onSelected: _submitting
                            ? null
                            : (on) => setState(
                                () => on ? _damage.add(e.key) : _damage.remove(e.key),
                              ),
                      ),
                  ],
                ),
                if (_damage.isNotEmpty) ...[
                  TextField(
                    key: const Key('damage-estimate'),
                    controller: _estimate,
                    enabled: !_submitting,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(
                      labelText: 'Ước tính bồi thường (đ, nháp)',
                    ),
                  ),
                  TextField(
                    key: const Key('damage-note'),
                    controller: _damageNote,
                    enabled: !_submitting,
                    maxLength: 300,
                    decoration: const InputDecoration(labelText: 'Mô tả hư hỏng'),
                  ),
                ],
                TextField(
                  key: const Key('left-items'),
                  controller: _leftItems,
                  enabled: !_submitting,
                  maxLength: 300,
                  decoration: const InputDecoration(
                    labelText: 'Đồ khách để quên trong xe',
                  ),
                ),
              ],
              if (_error != null) ...[
                const SizedBox(height: 8),
                Text(_error!, style: const TextStyle(color: AppColors.danger)),
              ],
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: _submitting ? null : () => Navigator.of(context).pop(),
            child: const Text('Hủy'),
          ),
          FilledButton(
            onPressed: _submitting ? null : _submit,
            child: _submitting
                ? const SizedBox(
                    width: 18,
                    height: 18,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  )
                : Text(widget.submitLabel),
          ),
        ],
      ),
    );
  }
}
