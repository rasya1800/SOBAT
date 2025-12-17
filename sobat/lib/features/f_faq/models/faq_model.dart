// lib/features/f_faq/models/faq_model.dart
class FaqModel {
  final int id;
  final String question;
  final String answer; // boleh HTML
  final bool isActive;
  final int? userUpdate;
  final DateTime? lastUpdate;

  const FaqModel({
    required this.id,
    required this.question,
    required this.answer,
    required this.isActive,
    this.userUpdate,
    this.lastUpdate,
  });

  factory FaqModel.fromJson(Map<String, dynamic> j) => FaqModel(
    id: j['id'] as int,
    question: (j['question'] ?? '').toString(),
    answer: (j['answer'] ?? '').toString(),
    isActive: (j['isActive'] is bool)
        ? j['isActive'] as bool
        : (j['isActive']?.toString() == '1'),
    userUpdate: j['userUpdate'] is int ? j['userUpdate'] as int : null,
    lastUpdate: j['lastUpdate'] != null
        ? DateTime.tryParse(j['lastUpdate'].toString())
        : null,
  );
}
