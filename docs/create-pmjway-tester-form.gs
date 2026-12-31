/**
 * PMJWay Closed Testing & SUS Feedback Google Form Generator
 *
 * Cara guna (30 saat siap!):
 * 1. Buka https://script.new (log masuk akaun Google awak).
 * 2. Padam semua kod sedia ada, tampal (Ctrl+V) keseluruhan skrip ini.
 * 3. Tekan butang "Run" (ikon Play) -> klik "Review permissions" -> Allow.
 * 4. Lihat "Execution log" di bawah — salin "Share Link (Untuk Tester)" & "Edit Link"!
 */
function createPMJWayTesterForm() {
  var form = FormApp.create('PMJWay v0.8.1 — Pendaftaran Tester & Maklum Balas Ujian Lapangan (FYP JTMK)');

  form.setDescription(
    'Terima kasih kerana sudi menjadi penguji (Closed Tester) bagi projek FYP PMJWay: ' +
    'Campus Interactive Navigation & Directory System (Politeknik Mersing, Johor).\n\n' +
    'Borang ini mengandungi:\n' +
    '• Bahagian 1: Tutorial Pemasangan & Maklumat Tester\n' +
    '• Bahagian 2: Semakan Fungsi Utama PMJWay\n' +
    '• Bahagian 3: Penilaian Kebolehgunaan (SUS) & Cadangan Penambahbaikan\n\n' +
    'Anggaran masa: 3–5 minit sahaja.'
  );
  form.setCollectEmail(false);
  form.setProgressBar(true);
  form.setConfirmationMessage(
    'Terima kasih banyak atas kerjasama anda! Maklum balas anda amat membantu kami menambah baik PMJWay untuk pembentangan FYP JTMK Politeknik Mersing.'
  );

  // =========================================================================
  // BAHAGIAN 1: TUTORIAL PEMASANGAN & PENDAFTARAN TESTER
  // =========================================================================
  form.addSectionHeaderItem()
    .setTitle('Tutorial Pemasangan PMJWay (Android)')
    .setHelpText(
      'Sila ikut 5 langkah ringkas ini pada telefon Android anda:\n\n' +
      'LANGKAH 1 — Muat Turun APK Terkini\n' +
      'Buka pautan GitHub Releases: https://github.com/EraofXz/PMJWay/releases/latest\n' +
      'dan muat turun fail PMJWay-v0.8.1.apk (Package: com.pmjway.app).\n\n' +
      'LANGKAH 2 — Pengesahan Peranti (Jika Diminta oleh Google Play Protect / Android)\n' +
      'Jika telefon memaparkan skrin pengesahan pembangun terhad (Limited Distribution), ' +
      'imbas kod QR / salin kod pengesahan yang dipaparkan dan kongsikan kepada pembangun ' +
      '(Fawwaz) di WhatsApp atau di ruangan bawah supaya peranti anda disahkan.\n\n' +
      'LANGKAH 3 — Pasang Aplikasi (Install APK)\n' +
      'Buka fail APK yang dimuat turun. Jika diminta, benarkan "Install unknown apps" ' +
      'untuk pelayar / pengurus fail anda, kemudian tekan Install.\n\n' +
      'LANGKAH 4 — Tetapan Awal (3 Skrin Onboarding)\n' +
      '1/3 Pilih bahasa (BM / EN) dan tekan Mula Sekarang.\n' +
      '2/3 Pilih kelas anda (cth: DIT5C) supaya jadual waktu rasmi diisi automatik (atau tekan Langkau).\n' +
      '3/3 Tandakan persetujuan dan benarkan akses Kamera, Mikrofon, & Lokasi.\n\n' +
      'LANGKAH 5 — Cuba Navigasi & Fungsi Utama\n' +
      '• Cuba cari Lokasi Mula (ikon kanta pembesar, cth: TEC 3) -> Destinasi (cth: BK10).\n' +
      '• Cuba carian suara (ikon mikrofon) dan navigasi AR.\n' +
      '• Semak tab Jadual (Auto-Fill) & tab Profil (AR Guide / Report Issue).'
    );

  form.addTextItem()
    .setTitle('Nama Penuh / Nama Panggilan')
    .setRequired(true);

  form.addMultipleChoiceItem()
    .setTitle('Peranan Anda di Politeknik Mersing')
    .setChoiceValues([
      'Pelajar JTMK (DIT)',
      'Pelajar Jabatan Lain (JKE / JP)',
      'Pensyarah / Staf PMJ',
      'Pelawat / Lain-lain'
    ])
    .setRequired(true);

  form.addListItem()
    .setTitle('Kelas Anda (Untuk Pelajar DIT)')
    .setChoiceValues([
      'Tidak Berkenaan (Bukan Pelajar DIT)',
      'DIT1A', 'DIT1B', 'DIT1C',
      'DIT2A', 'DIT2B', 'DIT2C', 'DIT2D', 'DIT2E', 'DIT2F', 'DIT2G', 'DIT2H',
      'DIT3A', 'DIT3B', 'DIT3C',
      'DIT4A', 'DIT4B', 'DIT4C', 'DIT4D', 'DIT4E',
      'DIT5A', 'DIT5B', 'DIT5C'
    ])
    .setRequired(true);

  form.addTextItem()
    .setTitle('Model Telefon Android & Versi Android (cth: Xiaomi Redmi Note 13 / Android 14)')
    .setRequired(true);

  form.addTextItem()
    .setTitle('Kod Pengesahan Peranti / Friendly Device Name (Pilihan — isi jika telefon minta pengesahan)')
    .setHelpText('Biarkan kosong jika APK terus berjaya dipasang tanpa kod pengesahan.')
    .setRequired(false);

  form.addTextItem()
    .setTitle('No. WhatsApp atau Emel (Pilihan — untuk tujuan susulan jika ada kemas kini APK)')
    .setRequired(false);

  // =========================================================================
  // BAHAGIAN 2: SEMAKAN FUNGSI UTAMA PMJWAY
  // =========================================================================
  form.addPageBreakItem()
    .setTitle('Bahagian 2: Semakan Fungsi Utama PMJWay')
    .setHelpText('Sila jawab berdasarkan pengalaman sebenar anda menguji aplikasi PMJWay v0.8.1.');

  form.addMultipleChoiceItem()
    .setTitle('1. Adakah proses pemasangan APK dan tetapan awal (3 skrin Onboarding) berjalan lancar?')
    .setChoiceValues([
      'Ya, sangat lancar tanpa masalah',
      'Berjaya, tetapi ada sedikit kelengahan / kekeliruan',
      'Tidak berjaya dipasang / tersekat'
    ])
    .setRequired(true);

  form.addCheckboxItem()
    .setTitle('2. Ciri manakah yang telah anda cuba dan BERFUNGSI dengan baik? (Pilih semua yang berkenaan)')
    .setChoiceValues([
      'Animasi Intro Logo (Compass Snap) & Onboarding 3 Skrin',
      'Carian Lokasi Mula bilik-ke-bilik (cth: TEC 3 -> BK10)',
      'Carian Destinasi / Singkatan (cth: BK10, Makmal FIT)',
      'Carian Suara (Voice Search / Mikrofon)',
      'Navigasi AR (Anak panah biru, jarak Remaining, On Track)',
      'Jadual Kelas Auto-Fill (DIT1A–DIT5C)',
      'Mod Gelap & Cerah (Dark / Light Mode) serta Bahasa (BM / EN)',
      'Panduan Kalibrasi AR & Lapor Masalah di halaman Profil'
    ])
    .setRequired(true);

  form.addScaleItem()
    .setTitle('3. Kelancaran prestasi & skrol aplikasi pada telefon anda (FPS / responsif)')
    .setBounds(1, 5)
    .setLabels('1 - Sangat Lag', '5 - Sangat Licin (60+ FPS)')
    .setRequired(true);

  form.addScaleItem()
    .setTitle('4. Kejelasan reka bentuk antara muka (UI), saiz teks, dan susun atur butang')
    .setBounds(1, 5)
    .setLabels('1 - Sukar Dibaca', '5 - Sangat Jelas & Mesra Pengguna')
    .setRequired(true);

  form.addScaleItem()
    .setTitle('5. Ketepatan panduan arah AR & kemudahan memahami laluan kampus')
    .setBounds(1, 5)
    .setLabels('1 - Mengelirukan', '5 - Sangat Tepat & Mudah Diikut')
    .setRequired(true);

  // =========================================================================
  // BAHAGIAN 3: PENILAIAN KEBOLEHGUNAAN (SYSTEM USABILITY SCALE - SUS)
  // =========================================================================
  form.addPageBreakItem()
    .setTitle('Bahagian 3: Penilaian Kebolehgunaan (SUS) & Maklum Balas')
    .setHelpText(
      'Skala 1 = Sangat Tidak Setuju  |  3 = Neutral  |  5 = Sangat Setuju.\n' +
      'Data ini akan digunakan untuk pengiraan skor System Usability Scale (SUS) bagi laporan FYP.'
    );

  var susQuestions = [
    'SUS 1: Saya rasa saya akan kerap menggunakan aplikasi PMJWay ini.',
    'SUS 2: Saya mendapati aplikasi ini terlalu rumit tanpa keperluan.',
    'SUS 3: Saya rasa aplikasi ini mudah digunakan.',
    'SUS 4: Saya rasa saya memerlukan bantuan teknikal untuk menggunakan aplikasi ini.',
    'SUS 5: Saya mendapati pelbagai fungsi dalam aplikasi ini disepadukan dengan baik.',
    'SUS 6: Saya rasa terdapat terlalu banyak ketidakselarasan dalam aplikasi ini.',
    'SUS 7: Saya bayangkan kebanyakan pelajar akan cepat mahir menggunakan aplikasi ini.',
    'SUS 8: Saya mendapati aplikasi ini sukar atau janggal untuk digunakan.',
    'SUS 9: Saya berasa sangat yakin semasa menggunakan aplikasi ini.',
    'SUS 10: Saya perlu belajar banyak perkara sebelum boleh mula menggunakan aplikasi ini.'
  ];

  for (var i = 0; i < susQuestions.length; i++) {
    form.addScaleItem()
      .setTitle(susQuestions[i])
      .setBounds(1, 5)
      .setLabels('Sangat Tidak Setuju', 'Sangat Setuju')
      .setRequired(true);
  }

  form.addParagraphTextItem()
    .setTitle('Adakah anda menemui sebarang ralat (bug), masalah AR, mikrofon, atau isu paparan? Sila nyatakan jika ada.')
    .setRequired(false);

  form.addParagraphTextItem()
    .setTitle('Cadangan penambahbaikan untuk versi PMJWay seterusnya:')
    .setRequired(false);

  // Cipta Google Sheet secara automatik untuk kumpul jawapan tester!
  var sheet = SpreadsheetApp.create('PMJWay v0.8.1 — Jawapan Tester & Skor SUS');
  form.setDestination(FormApp.DestinationType.SPREADSHEET, sheet.getId());

  Logger.log('=====================================================');
  Logger.log('SIAP! Google Form PMJWay telah dicipta:');
  Logger.log('Share Link (Untuk Tester): ' + form.getPublishedUrl());
  Logger.log('Edit Link (Untuk Anda):    ' + form.getEditUrl());
  Logger.log('Google Sheet Jawapan:      ' + sheet.getUrl());
  Logger.log('=====================================================');
}
