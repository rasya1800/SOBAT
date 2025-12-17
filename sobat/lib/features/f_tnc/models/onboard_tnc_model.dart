class OnboardTncModel {
  final int id;
  final int nourut;
  final String? title;
  final String? description;
  final String? sourceType;

  OnboardTncModel({
    required this.id,
    required this.nourut,
    this.title,
    this.description,
    this.sourceType,
  });

  /// 🧹 Fungsi bantu untuk bersihkan tag HTML
  static String _cleanHtml(String? input) {
    if (input == null) return '';
    final regex = RegExp(r'<[^>]*>', multiLine: true, caseSensitive: false);
    return input.replaceAll(regex, '').trim();
  }

  factory OnboardTncModel.fromJson(Map<String, dynamic> json) {
    // ambil raw deskripsi dulu
    final rawDesc = json['desC_TNC'] ?? json['desc_TNC'] ?? '';

    return OnboardTncModel(
      id: json['iD_'] ?? json['id_'] ?? 0,
      nourut: json['nO_URUT'] ?? json['no_urut'] ?? 0,
      title: json['titlE_TNC'] ?? json['title_TNC'] ?? '',
      description: _cleanHtml(rawDesc.toString()), // ✅ aman
      sourceType: json['sourcE_TYPE'] ?? json['SOURCE_TYPE'] ?? '',
    );
  }

  bool get isTnc => sourceType == '1';
  bool get isPrivacy => sourceType == '2';
}
