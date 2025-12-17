class AboutUsModel {
  final int id;
  final String? aboutDesc; // boleh HTML
  final int? userUpdate;
  final DateTime? lastUpdate;

  const AboutUsModel({
    required this.id,
    this.aboutDesc,
    this.userUpdate,
    this.lastUpdate,
  });

  factory AboutUsModel.fromJson(Map<String, dynamic> j) => AboutUsModel(
    id: j['id'] is int ? j['id'] : int.tryParse('${j['id']}') ?? 0,
    aboutDesc:
        j['aboutDesc']?.toString() ?? j['ABOUT_DESC']?.toString(), // jaga-jaga
    userUpdate: j['userUpdate'] is int
        ? j['userUpdate']
        : int.tryParse('${j['userUpdate'] ?? ''}'),
    lastUpdate: j['lastUpdate'] != null
        ? DateTime.tryParse(j['lastUpdate'].toString())
        : (j['LASTUPDATE'] != null
              ? DateTime.tryParse(j['LASTUPDATE'].toString())
              : null),
  );
}
