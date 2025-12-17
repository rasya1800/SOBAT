import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:sobat/features/f_tnc/models/onboard_tnc_model.dart';
import '/configs/app_routes.dart';
import '../features/f_image/services/image_service.dart';
import '../features/f_image/models/image_model.dart';
import '../features/f_tnc/services/tnc_service.dart';
import '../features/f_tnc/models/tnc_model.dart';
import '../../../constants/constant.dart';

class OnboardingScreen extends StatefulWidget {
  @override
  _OnboardingScreenState createState() => _OnboardingScreenState();
}

class _OnboardingScreenState extends State<OnboardingScreen> {
  final PageController _pageController = PageController();
  int _currentIndex = 0;

  bool _acceptedTerms = false;
  bool _acceptedPrivacy = false;
  bool _showTermsForm = true;

  // 🔹 Service
  late final ImagesApi _api = ImagesApi('${AppConstants.apiUrl}');
  late final TncApi _tncService = TncApi('${AppConstants.apiUrl}');

  // 🔹 State Slider
  bool _loadingSlides = true;
  String? _slideError;
  List<SobImage> _slides = [];

  // 🔹 State TnC
  bool _loadingTnc = true;
  String? _tncError;
  List<TncModel> _tncList = [];
  List<OnboardTncModel> _policies = [];

  @override
  void initState() {
    super.initState();
    _loadTnc(); // hanya load T&C dulu (slider nanti setelah lanjut)
  }

  /// 🔸 Load Syarat & Ketentuan
  Future<void> _loadTnc() async {
    setState(() {
      _loadingTnc = true;
      _tncError = null;
      _showTermsForm = true;
    });

    try {
      final list = await _tncService.fetchOnboardList().timeout(
        const Duration(seconds: 10),
      );

      if (!mounted) return;
      setState(() {
        _policies = list;
        _loadingTnc = false;
      });
    } catch (e) {
      setState(() {
        _tncError = e.toString();
        _loadingTnc = false;
      });
    }
  }

  /// 🔸 Load Slider setelah setuju T&C
  Future<void> _loadSlides() async {
    if (!mounted) return;
    setState(() {
      _loadingSlides = true;
      _slideError = null;
    });

    try {
      final list = await _api
          .fetchByType('SLIDER')
          .timeout(const Duration(seconds: 8));
      if (!mounted) return;
      setState(() {
        _slides = list;
        _loadingSlides = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _slideError = e.toString();
        _slides = [];
        _loadingSlides = false;
      });
    }
  }

  void _go(String route) => Get.offAllNamed(route);

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.white,
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        toolbarHeight: 100,
        title: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 3.0),
          child: Image.asset('assets/logo.png', height: 70),
        ),
        iconTheme: const IconThemeData(color: Colors.white),
      ),

      body: SafeArea(
        child: AnimatedSwitcher(
          duration: const Duration(milliseconds: 300),
          child: _showTermsForm
              ? _buildTermsForm()
              : (_loadingSlides || _slideError != null)
              ? const Center(child: CircularProgressIndicator())
              : _buildSlider(),
        ),
      ),
    );
  }

  Widget _buildTermsForm() {
    if (_loadingTnc) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_tncError != null) {
      return Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              'Gagal memuat data:\n$_tncError',
              textAlign: TextAlign.center,
              style: const TextStyle(color: Colors.red),
            ),
            const SizedBox(height: 12),
            OutlinedButton.icon(
              icon: const Icon(Icons.refresh),
              label: const Text("Coba Lagi"),
              onPressed: _loadTnc,
            ),
          ],
        ),
      );
    }

    // Pisahkan TnC & Privacy
    final tncList = _policies.where((e) => e.isTnc).toList();
    final privacyList = _policies.where((e) => e.isPrivacy).toList();

    return Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text(
            "Syarat & Ketentuan dan Kebijakan Privasi",
            style: TextStyle(
              fontSize: 22,
              fontWeight: FontWeight.bold,
              color: Color(0xFF12429A),
            ),
          ),
          const SizedBox(height: 16),

          // Scroll semua konten
          Expanded(
            child: SingleChildScrollView(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  // ==========================
                  //  Bagian TNC
                  // ==========================
                  const Text(
                    "🟦 Syarat & Ketentuan",
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                      color: Colors.black87,
                    ),
                  ),
                  const SizedBox(height: 8),
                  ...tncList.map(
                    (t) => Padding(
                      padding: const EdgeInsets.only(bottom: 12),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            "${t.nourut}. ${t.title}",
                            style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              color: Colors.black87,
                            ),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            t.description ?? '-',
                            textAlign: TextAlign.justify, // ✅ Rata kanan-kiri
                            style: const TextStyle(
                              color: Colors.black54,
                              height: 1.4,
                              fontSize: 14,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),

                  const SizedBox(height: 24),

                  // ==========================
                  //  Bagian PRIVACY
                  // ==========================
                  const Text(
                    "🟪 Kebijakan Privasi",
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                      color: Colors.black87,
                    ),
                  ),
                  const SizedBox(height: 8),
                  ...privacyList.map(
                    (p) => Padding(
                      padding: const EdgeInsets.only(bottom: 12),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            "${p.nourut}. ${p.title}",
                            style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              color: Colors.black87,
                            ),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            p.description ?? '-',
                            textAlign: TextAlign.justify, // ✅ Rata kanan-kiri
                            style: const TextStyle(
                              color: Colors.black54,
                              height: 1.4,
                              fontSize: 14,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),

          // ==========================
          //  Checkbox & tombol lanjut
          // ==========================
          const SizedBox(height: 16),

          // 🔹 Checklist TNC
          Row(
            children: [
              Checkbox(
                value: _acceptedTerms,
                activeColor: const Color(0xFF12429A),
                onChanged: (v) => setState(() => _acceptedTerms = v ?? false),
              ),
              const Expanded(
                child: Text(
                  "Saya telah membaca dan menyetujui seluruh syarat & ketentuan di atas.",
                  style: TextStyle(fontSize: 14),
                ),
              ),
            ],
          ),

          // 🔹 Checklist PRIVACY
          Row(
            children: [
              Checkbox(
                value: _acceptedPrivacy,
                activeColor: const Color(0xFF12429A),
                onChanged: (v) => setState(() => _acceptedPrivacy = v ?? false),
              ),
              const Expanded(
                child: Text(
                  "Saya telah membaca dan menyetujui kebijakan privasi di atas.",
                  style: TextStyle(fontSize: 14),
                ),
              ),
            ],
          ),

          const SizedBox(height: 16),

          SizedBox(
            width: double.infinity,
            child: ElevatedButton(
              onPressed: (_acceptedTerms && _acceptedPrivacy)
                  ? () async {
                      setState(() => _showTermsForm = false);
                      await Future.delayed(const Duration(milliseconds: 250));
                      await _loadSlides();
                    }
                  : null,
              style: ElevatedButton.styleFrom(
                backgroundColor: (_acceptedTerms && _acceptedPrivacy)
                    ? const Color(0xFF12429A)
                    : Colors.grey,
                padding: const EdgeInsets.symmetric(vertical: 14),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(24),
                ),
              ),
              child: const Text(
                "Lanjut",
                style: TextStyle(fontSize: 16, color: Colors.white),
              ),
            ),
          ),
          const SizedBox(height: 10),
        ],
      ),
    );
  }

  // 🔹 2️⃣ Halaman Slider setelah setuju
  Widget _buildSlider() {
    final bool hasData = _slides.isNotEmpty;
    final int pageCount = hasData ? _slides.length : 3;

    return Column(
      children: [
        Expanded(
          child: PageView.builder(
            controller: _pageController,
            itemCount: pageCount,
            onPageChanged: (i) => setState(() => _currentIndex = i),
            itemBuilder: (context, index) {
              if (_slides.isEmpty) {
                return SvgPicture.asset('assets/onboard${index + 1}.svg');
              }
              final s = _slides[index];
              final bytes = s.bytes;
              return Padding(
                padding: const EdgeInsets.only(top: 60.0),
                child: (s.isSvg && bytes != null)
                    ? SvgPicture.memory(bytes, fit: BoxFit.contain)
                    : (bytes != null)
                    ? Image.memory(bytes, fit: BoxFit.contain, height: 250)
                    : const Icon(
                        Icons.image_not_supported_outlined,
                        size: 120,
                        color: Colors.grey,
                      ),
              );
            },
          ),
        ),
        const SizedBox(height: 24),
        _CaptionAndDots(
          title: hasData ? (_slides[_currentIndex].title ?? '') : "Aquaproof",
          desc: hasData
              ? (_slides[_currentIndex].description ?? '')
              : "Bangunan Tahan Cuaca",
          pageCount: pageCount,
          currentIndex: _currentIndex,
        ),
        const SizedBox(height: 24),
        SafeArea(
          minimum: const EdgeInsets.fromLTRB(16, 8, 16, 16),
          child: AnimatedSwitcher(
            duration: const Duration(milliseconds: 200),
            child: (_slides.isNotEmpty && _currentIndex == _slides.length - 1)
                ? _buildBottomAuthButtons()
                : _buildNextButton(),
          ),
        ),
      ],
    );
  }

  Widget _buildBottomAuthButtons() => Column(
    key: const ValueKey('last-page'),
    mainAxisSize: MainAxisSize.min,
    children: [
      SizedBox(
        width: double.infinity,
        child: ElevatedButton(
          onPressed: () => _go(AppRoutes.AUTHLOGIN),
          style: ElevatedButton.styleFrom(
            backgroundColor: const Color(0xFF12429A),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(24),
            ),
            padding: const EdgeInsets.symmetric(vertical: 14),
          ),
          child: const Text(
            'Masuk',
            style: TextStyle(fontSize: 16, color: Colors.white),
          ),
        ),
      ),
      const SizedBox(height: 12),
      SizedBox(
        width: double.infinity,
        child: OutlinedButton(
          onPressed: () => _go(AppRoutes.AUTH),
          style: OutlinedButton.styleFrom(
            side: const BorderSide(color: Color(0xFF12429A)),
            foregroundColor: const Color(0xFF12429A),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(24),
            ),
            padding: const EdgeInsets.symmetric(vertical: 14),
          ),
          child: const Text('Daftar', style: TextStyle(fontSize: 16)),
        ),
      ),
    ],
  );

  Widget _buildNextButton() => SizedBox(
    key: const ValueKey('not-last'),
    width: double.infinity,
    child: ElevatedButton(
      onPressed: _slides.isNotEmpty
          ? () => _pageController.nextPage(
              duration: const Duration(milliseconds: 300),
              curve: Curves.easeInOut,
            )
          : _loadSlides,
      style: ElevatedButton.styleFrom(
        backgroundColor: Colors.white,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(24),
          side: const BorderSide(color: Color(0xFF12429A)),
        ),
        padding: const EdgeInsets.symmetric(vertical: 14),
      ),
      child: Text(
        _slides.isNotEmpty ? 'Selanjutnya' : 'Muat ulang',
        style: const TextStyle(fontSize: 16, color: Color(0xFF12429A)),
      ),
    ),
  );
}

class _CaptionAndDots extends StatelessWidget {
  const _CaptionAndDots({
    required this.title,
    required this.desc,
    required this.pageCount,
    required this.currentIndex,
  });

  final String title;
  final String desc;
  final int pageCount;
  final int currentIndex;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Text(
          title,
          style: const TextStyle(
            fontSize: 22,
            fontWeight: FontWeight.bold,
            color: Color(0xFF12429A),
          ),
        ),
        const SizedBox(height: 8),
        Text(
          desc,
          style: TextStyle(color: Colors.grey[700], height: 1.3),
          textAlign: TextAlign.center,
        ),
        const SizedBox(height: 16),
        Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: List.generate(pageCount, (i) {
            final active = currentIndex == i;
            return AnimatedContainer(
              duration: const Duration(milliseconds: 300),
              margin: const EdgeInsets.symmetric(horizontal: 4),
              width: active ? 20 : 10,
              height: 10,
              decoration: BoxDecoration(
                color: active ? const Color(0xFF12429A) : Colors.grey[300],
                borderRadius: BorderRadius.circular(8),
              ),
            );
          }),
        ),
      ],
    );
  }
}
