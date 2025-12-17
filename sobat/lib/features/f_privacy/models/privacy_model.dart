class PrivacyModel {
  final int id;
  final String title;
  final String descHtml; // konten HTML
  final bool isActive;
  final DateTime? lastUpdate;

  const PrivacyModel({
    required this.id,
    required this.title,
    required this.descHtml,
    required this.isActive,
    this.lastUpdate,
  });

  factory PrivacyModel.fromJson(Map<String, dynamic> j) => PrivacyModel(
    id: j['id'] as int,
    title: (j['title'] ?? '').toString(),
    descHtml: (j['desc'] ?? '').toString(),
    isActive: j['isActive'] == true || j['isActive']?.toString() == '1',
    lastUpdate: j['lastUpdate'] != null
        ? DateTime.tryParse(j['lastUpdate'].toString())
        : null,
  );
}
