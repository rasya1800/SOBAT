// lib/features/f_poin/models/poin_model.dart
class PoinModel {
  final int id;
  final int poin;
  final String keterangan;
  final String statusPPOB;
  final DateTime tanggal;
  final String direction; // '+' / '-'

  PoinModel({
    required this.id,
    required this.poin,
    required this.keterangan,
    required this.statusPPOB,
    required this.tanggal,
    required this.direction,
  });
}
