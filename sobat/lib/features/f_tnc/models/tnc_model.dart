class TncModel {
  final int id;
  final int noUrut;
  final String title;
  final String description;
  final bool status;
  final String? userUpdate;
  final DateTime? lastUpdate;

  const TncModel({
    required this.id,
    required this.noUrut,
    required this.title,
    required this.description,
    required this.status,
    this.userUpdate,
    this.lastUpdate,
  });

  factory TncModel.fromJson(Map<String, dynamic> j) => TncModel(
    id: j['id'] as int,
    noUrut: (j['noUrut'] is int)
        ? j['noUrut'] as int
        : int.tryParse('${j['noUrut']}') ?? 0,
    title: (j['title'] ?? '').toString(),
    description: (j['description'] ?? '').toString(),
    status: (j['status'] is bool)
        ? j['status'] as bool
        : (j['status']?.toString() == '1'),
    userUpdate: j['userUpdate']?.toString(),
    lastUpdate: j['lastUpdate'] != null
        ? DateTime.tryParse(j['lastUpdate'].toString())
        : null,
  );
}
