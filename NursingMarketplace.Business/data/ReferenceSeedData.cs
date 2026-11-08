namespace NursingMarketplace.Business.Data;

public sealed record CitySeed(string NameAr, string NameEn);

public sealed record GovernorateSeed(
    string NameAr,
    string NameEn,
    IReadOnlyList<CitySeed> Cities);

public sealed record SpecialtySeed(
    string NameAr,
    string NameEn,
    string Description);

public sealed record ServiceSeed(
    string NameAr,
    string NameEn,
    IReadOnlyList<string> SpecialtyNames);

/// <summary>
/// The deterministic reference data shipped with the platform: Egypt governorates
/// and main cities, nursing specialties, and the starter service catalogue.
/// The names are the stable keys used by the idempotent seeder.
/// </summary>
public static class ReferenceSeedData
{
    public static IReadOnlyList<GovernorateSeed> Governorates { get; } =
    [
        new("الإسكندرية", "Alexandria",
        [
            new("الإسكندرية", "Alexandria"),
            new("سموحة", "Smouha"),
            new("سيدي جابر", "Sidi Gaber"),
            new("المنتزه", "El Montazah"),
            new("برج العرب", "Borg El Arab")
        ]),
        new("أسوان", "Aswan",
        [
            new("أسوان", "Aswan"),
            new("كوم أمبو", "Kom Ombo"),
            new("إدفو", "Edfu"),
            new("أبو سمبل", "Abu Simbel")
        ]),
        new("أسيوط", "Assiut",
        [
            new("أسيوط", "Assiut"),
            new("ديروط", "Dairut"),
            new("منفلوط", "Manfalut"),
            new("أبنوب", "Abnoub")
        ]),
        new("البحيرة", "Beheira",
        [
            new("دمنهور", "Damanhour"),
            new("كفر الدوار", "Kafr El Dawwar"),
            new("رشيد", "Rashid"),
            new("إيتاي البارود", "Itay El Barud")
        ]),
        new("بني سويف", "Beni Suef",
        [
            new("بني سويف", "Beni Suef"),
            new("ناصر", "Nasser"),
            new("إهناسيا", "Ihnasia"),
            new("ببا", "Biba")
        ]),
        new("القاهرة", "Cairo",
        [
            new("القاهرة", "Cairo"),
            new("مدينة نصر", "Nasr City"),
            new("مصر الجديدة", "Heliopolis"),
            new("المعادي", "Maadi"),
            new("القاهرة الجديدة", "New Cairo"),
            new("شبرا", "Shubra")
        ]),
        new("الدقهلية", "Dakahlia",
        [
            new("المنصورة", "Mansoura"),
            new("طلخا", "Talkha"),
            new("ميت غمر", "Mit Ghamr"),
            new("بلقاس", "Belqas")
        ]),
        new("دمياط", "Damietta",
        [
            new("دمياط", "Damietta"),
            new("دمياط الجديدة", "New Damietta"),
            new("فرسكور", "Faraskur"),
            new("كفر سعد", "Kafr Saad")
        ]),
        new("الفيوم", "Fayoum",
        [
            new("الفيوم", "Fayoum"),
            new("سنورس", "Senuris"),
            new("إبشواي", "Ibshway"),
            new("طامية", "Tamiya")
        ]),
        new("الغربية", "Gharbia",
        [
            new("طنطا", "Tanta"),
            new("المحلة الكبرى", "Mahalla El Kubra"),
            new("كفر الزيات", "Kafr El Zayat"),
            new("زفتى", "Zifta")
        ]),
        new("الجيزة", "Giza",
        [
            new("الجيزة", "Giza"),
            new("الدقي", "Dokki"),
            new("المهندسين", "Mohandessin"),
            new("6 أكتوبر", "6th of October"),
            new("الشيخ زايد", "Sheikh Zayed"),
            new("فيصل", "Faisal")
        ]),
        new("الإسماعيلية", "Ismailia",
        [
            new("الإسماعيلية", "Ismailia"),
            new("فايد", "Fayed"),
            new("أبو صوير", "Abu Suwir"),
            new("القنطرة شرق", "Qantara East")
        ]),
        new("كفر الشيخ", "Kafr El Sheikh",
        [
            new("كفر الشيخ", "Kafr El Sheikh"),
            new("دسوق", "Desouk"),
            new("بلطيم", "Baltim"),
            new("فوة", "Fuwwah")
        ]),
        new("الأقصر", "Luxor",
        [
            new("الأقصر", "Luxor"),
            new("إسنا", "Esna"),
            new("أرمنت", "Armant"),
            new("الطود", "El Tod")
        ]),
        new("مطروح", "Matrouh",
        [
            new("مرسى مطروح", "Marsa Matrouh"),
            new("العلمين", "El Alamein"),
            new("سيوة", "Siwa"),
            new("السلوم", "Sallum")
        ]),
        new("المنوفية", "Menofia",
        [
            new("شبين الكوم", "Shebin El Kom"),
            new("منوف", "Menouf"),
            new("أشمون", "Ashmoun"),
            new("مدينة السادات", "Sadat City")
        ]),
        new("المنيا", "Minya",
        [
            new("المنيا", "Minya"),
            new("ملوي", "Mallawi"),
            new("بني مزار", "Beni Mazar"),
            new("سمالوط", "Samalout")
        ]),
        new("الوادي الجديد", "New Valley",
        [
            new("الخارجة", "Kharga"),
            new("الداخلة", "Dakhla"),
            new("الفرافرة", "Farafra"),
            new("باريس", "Baris")
        ]),
        new("شمال سيناء", "North Sinai",
        [
            new("العريش", "Arish"),
            new("بئر العبد", "Bir El Abd"),
            new("رفح", "Rafah"),
            new("الشيخ زويد", "Sheikh Zuweid")
        ]),
        new("بورسعيد", "Port Said",
        [
            new("بورسعيد", "Port Said"),
            new("بورفؤاد", "Port Fouad"),
            new("المناخ", "El Manakh")
        ]),
        new("القليوبية", "Qalyubia",
        [
            new("بنها", "Banha"),
            new("شبرا الخيمة", "Shubra El Kheima"),
            new("قليوب", "Qalyub"),
            new("الخانكة", "Khanka")
        ]),
        new("قنا", "Qena",
        [
            new("قنا", "Qena"),
            new("نجع حمادي", "Nag Hammadi"),
            new("قفط", "Qift"),
            new("دشنا", "Deshna")
        ]),
        new("البحر الأحمر", "Red Sea",
        [
            new("الغردقة", "Hurghada"),
            new("سفاجا", "Safaga"),
            new("مرسى علم", "Marsa Alam"),
            new("القصير", "El Quseir")
        ]),
        new("الشرقية", "Sharkia",
        [
            new("الزقازيق", "Zagazig"),
            new("العاشر من رمضان", "Tenth of Ramadan"),
            new("بلبيس", "Bilbeis"),
            new("أبو حماد", "Abu Hammad")
        ]),
        new("سوهاج", "Sohag",
        [
            new("سوهاج", "Sohag"),
            new("أخميم", "Akhmim"),
            new("جرجا", "Girga"),
            new("طهطا", "Tahta")
        ]),
        new("جنوب سيناء", "South Sinai",
        [
            new("شرم الشيخ", "Sharm El Sheikh"),
            new("دهب", "Dahab"),
            new("نويبع", "Nuweiba"),
            new("سانت كاترين", "Saint Catherine")
        ]),
        new("السويس", "Suez",
        [
            new("السويس", "Suez"),
            new("العين السخنة", "Ain Sokhna"),
            new("عتاقة", "Attaka")
        ])
    ];

    public static IReadOnlyList<SpecialtySeed> Specialties { get; } =
    [
        new("تمريض المسنين", "Geriatric Nursing",
            "Nursing care for elderly patients."),
        new("التمريض الباطني والجراحي", "Medical-Surgical Nursing",
            "Medical and post-surgical nursing care."),
        new("تمريض الأطفال", "Pediatric Nursing",
            "Nursing care for children."),
        new("تمريض الأمومة وحديثي الولادة", "Maternal & Neonatal Nursing",
            "Care for mothers and newborns."),
        new("تمريض الرعاية الحرجة والطوارئ", "Critical Care & Emergency Nursing",
            "Critical and emergency nursing care."),
        new("تمريض صحة المجتمع والأسرة", "Community & Family Health Nursing",
            "Family and community healthcare."),
        new("تمريض الصحة النفسية", "Psychiatric & Mental Health Nursing",
            "Mental health nursing."),
        new("تخصصات أخرى", "Other Specializations",
            "Dialysis, oncology, operating-room nursing, and similar specializations.")
    ];

    public static IReadOnlyList<ServiceSeed> Services { get; } =
    [
        new("الحقن والكانيولا", "Injections & Cannula",
        [
            "Medical-Surgical Nursing",
            "Critical Care & Emergency Nursing"
        ]),
        new("تغيير الضمادات", "Wound Dressing",
        [
            "Medical-Surgical Nursing",
            "Community & Family Health Nursing"
        ]),
        new("رعاية ما بعد الجراحة", "Post-Operative Care",
        [
            "Medical-Surgical Nursing",
            "Critical Care & Emergency Nursing"
        ]),
        new("رعاية المسنين", "Elderly Care",
        [
            "Geriatric Nursing",
            "Community & Family Health Nursing"
        ]),
        new("رعاية حديثي الولادة", "Newborn Care",
        [
            "Pediatric Nursing",
            "Maternal & Neonatal Nursing"
        ]),
        new("رعاية ما بعد العناية المركزة", "Post-ICU Care",
        [
            "Critical Care & Emergency Nursing",
            "Medical-Surgical Nursing"
        ])
    ];
}
