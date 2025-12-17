class AyopopProduct {
  final int id;
  final String name;
  final String? description;
  final String code;
  final String? logo;
  final int amount;
  final int? cost; // <-- ganti ke int?
  final String? biller;
  final String? category;
  final bool active;
  final String? type;
  final int? userupdate;
  final DateTime? lastupdate; // <-- bikin nullable

  AyopopProduct({
    required this.id,
    required this.name,
    this.description,
    required this.code,
    this.logo,
    required this.amount,
    this.cost,
    this.biller,
    this.category,
    required this.active,
    this.type,
    this.userupdate,
    this.lastupdate,
  });

  // helper konversi dinamis -> int
  static int _toInt(dynamic v, {int def = 0}) {
    if (v == null) return def;
    if (v is int) return v;
    if (v is double) return v.toInt();
    if (v is String) return int.tryParse(v) ?? def;
    return def;
  }

  factory AyopopProduct.fromJson(Map<String, dynamic> json) {
    final lastRaw = json['lastupdate'];
    DateTime? last;
    if (lastRaw != null) {
      last = DateTime.tryParse(lastRaw.toString());
    }

    return AyopopProduct(
      // dukung beberapa kemungkinan key
      id: _toInt(json['id'] ?? json['ID_'] ?? json['iD_']),
      name: (json['name'] ?? json['HADIAH'] ?? '').toString(),
      description: json['description']?.toString(),
      code: (json['code'] ?? json['CODE_'] ?? '').toString(),
      logo: json['logo']?.toString(),
      amount: _toInt(json['amount'] ?? json['DISPLAY_POINT']),
      cost: _toInt(json['cost'], def: 0),
      biller: json['biller']?.toString() ?? json['TYPE_']?.toString(),
      category: json['category']?.toString(),
      active: json['active'] == true || json['STATUS'] == true,
      type: json['type']?.toString() ?? json['TYPE_']?.toString(),
      userupdate: _toInt(json['userupdate']),
      lastupdate: last,
    );
  }
}
