import 'dart:convert';
import 'dart:typed_data';

class CatalogModel {
  final int id;
  final String nameProduct;
  final String? linkProduct;
  final String? imageBase64;
  final String? description;
  final bool status;
  final String? userUpdate;
  final DateTime? lastUpdate;

  const CatalogModel({
    required this.id,
    required this.nameProduct,
    this.linkProduct,
    this.imageBase64,
    this.description,
    required this.status,
    this.userUpdate,
    this.lastUpdate,
  });

  factory CatalogModel.fromJson(Map<String, dynamic> j) => CatalogModel(
    id: j['id'] as int,
    nameProduct: (j['nameProduct'] ?? '').toString(),
    linkProduct: j['linkProduct']?.toString(),
    imageBase64: j['imageBase64']?.toString(),
    description: j['description']?.toString(),
    status: (j['status'] is bool)
        ? (j['status'] as bool)
        : (j['status']?.toString() == '1'),
    userUpdate: j['userUpdate']?.toString(),
    lastUpdate: j['lastUpdate'] != null
        ? DateTime.tryParse(j['lastUpdate'].toString())
        : null,
  );

  Uint8List? get imageBytes {
    if (imageBase64 == null || imageBase64!.isEmpty) return null;
    final s = imageBase64!;
    final clean = s.contains(',') ? s.split(',').last : s; // dukung data URI
    try {
      return base64Decode(clean);
    } catch (_) {
      return null;
    }
  }
}
