import 'dart:convert';
import 'dart:typed_data';

class SobImage {
  final int id;
  final String? title;
  final String? description;
  final String? type;
  final DateTime? startDate;
  final DateTime? endDate;
  final String? imageBase64;

  SobImage({
    required this.id,
    this.title,
    this.description,
    this.type,
    this.startDate,
    this.endDate,
    this.imageBase64,
  });

  factory SobImage.fromJson(Map<String, dynamic> j) => SobImage(
    id: j['id'] as int,
    title: j['title']?.toString(),
    description: j['description']?.toString(),
    type: j['type']?.toString(),
    startDate: j['startDate'] != null
        ? DateTime.tryParse(j['startDate'].toString())
        : null,
    endDate: j['endDate'] != null
        ? DateTime.tryParse(j['endDate'].toString())
        : null,
    imageBase64: j['imageBase64']?.toString(),
  );

  /// Decode base64 → bytes (mendukung data URI "data:...;base64,....")
  Uint8List? get bytes {
    final s = imageBase64;
    if (s == null || s.isEmpty) return null;
    final payload = s.contains(',') ? s.split(',').last : s;
    try {
      return base64Decode(payload);
    } catch (_) {
      return null;
    }
  }

  /// Deteksi SVG: coba baca sebagai UTF8 dan cek tag <svg
  bool get isSvg {
    final b = bytes;
    if (b == null) return false;
    try {
      final t = utf8.decode(b, allowMalformed: true).trimLeft();
      return t.startsWith('<svg');
    } catch (_) {
      return false;
    }
  }
}
