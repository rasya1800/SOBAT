class VoucherModel {
  final String code;
  final int poin;

  VoucherModel({required this.code, required this.poin});

  factory VoucherModel.fromJson(Map<String, dynamic> json) =>
      VoucherModel(code: json['code'] ?? '', poin: json['poin'] ?? '');
}
