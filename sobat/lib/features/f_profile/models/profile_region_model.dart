class RegionItem {
  final String code;
  final String name;
  RegionItem({required this.code, required this.name});
  factory RegionItem.fromJson(Map<String, dynamic> j) {
    final c = (j['code'] ?? j['id'])?.toString(); // wilayah.id pakai 'code'
    final n = j['name']?.toString();
    return RegionItem(code: c ?? '', name: n ?? '');
  }
}
