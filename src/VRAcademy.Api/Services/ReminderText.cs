namespace VRAcademy.Api.Services;

internal sealed record ReminderText(string Subject, string Due, string Open, string Expiry, string Portal)
{
    // The database supplies Serbian and English titles. Other locales use the portal catalog.
    private static readonly string[] CourseCodes = [
        "fire-protection", "radioactive-materials", "first-aid", "working-at-heights",
        "forklift-safety", "personal-protective-equipment", "confined-space-entry", "gas-leak-response"
    ];
    private static readonly Dictionary<string, string[]> Titles = new()
    {
        ["es"] = ["Protección contra incendios", "Manipulación de materiales radiactivos", "Formación en primeros auxilios", "Trabajo en altura", "Seguridad con carretillas elevadoras", "Equipos de protección personal", "Entrada en espacios confinados", "Respuesta ante fugas de gas"],
        ["fr"] = ["Protection incendie", "Manipulation de matières radioactives", "Formation aux premiers secours", "Travail en hauteur", "Sécurité des chariots élévateurs", "Équipements de protection individuelle", "Entrée en espace confiné", "Intervention en cas de fuite de gaz"],
        ["de"] = ["Brandschutz", "Umgang mit radioaktiven Stoffen", "Erste-Hilfe-Training", "Arbeiten in der Höhe", "Staplersicherheit", "Persönliche Schutzausrüstung", "Betreten enger Räume", "Reaktion auf Gaslecks"],
        ["pt"] = ["Proteção contra incêndios", "Manuseio de materiais radioativos", "Treinamento de primeiros socorros", "Trabalho em altura", "Segurança com empilhadeiras", "Equipamento de proteção individual", "Entrada em espaço confinado", "Resposta a vazamento de gás"],
        ["ar"] = ["الحماية من الحرائق", "التعامل مع المواد المشعة", "تدريب الإسعافات الأولية", "العمل على ارتفاعات", "سلامة الرافعات الشوكية", "معدات الوقاية الشخصية", "دخول الأماكن المغلقة", "الاستجابة لتسرب الغاز"],
        ["zh"] = ["消防安全", "放射性材料处理", "急救培训", "高处作业", "叉车安全", "个人防护装备", "进入受限空间", "燃气泄漏响应"],
        ["ja"] = ["防火対策", "放射性物質の取り扱い", "応急処置トレーニング", "高所作業", "フォークリフト安全", "個人用保護具", "閉所への立入り", "ガス漏れ対応"],
        ["hi"] = ["अग्नि सुरक्षा", "रेडियोधर्मी सामग्री प्रबंधन", "प्राथमिक उपचार प्रशिक्षण", "ऊंचाई पर काम", "फोर्कलिफ्ट सुरक्षा", "व्यक्तिगत सुरक्षा उपकरण", "सीमित स्थान में प्रवेश", "गैस रिसाव प्रतिक्रिया"],
    };

    internal static string CourseTitle(string language, string code, string sr, string en)
    {
        if (language == "sr") return sr;
        var index = Array.IndexOf(CourseCodes, code);
        return index >= 0 && Titles.TryGetValue(language, out var names) ? names[index] : en;
    }

    internal static readonly IReadOnlyDictionary<string, ReminderText> Languages = new Dictionary<string, ReminderText>
    {
        ["sr"] = new("Podsetnik za obuke i sertifikate", "Rok za polaganje", "Nezavršena obuka", "Sertifikat ističe", "Moj portal"),
        ["en"] = new("Training and certificate reminder", "Training due", "Unfinished training", "Certificate expires", "My portal"),
        ["es"] = new("Recordatorio de formación y certificados", "Fecha límite", "Formación pendiente", "El certificado vence", "Mi portal"),
        ["fr"] = new("Rappel de formation et de certification", "Échéance de formation", "Formation inachevée", "Expiration du certificat", "Mon portail"),
        ["de"] = new("Erinnerung an Schulungen und Zertifikate", "Schulungsfrist", "Offene Schulung", "Zertifikat läuft ab", "Mein Portal"),
        ["pt"] = new("Lembrete de formação e certificados", "Prazo da formação", "Formação pendente", "O certificado expira", "Meu portal"),
        ["ar"] = new("تذكير بالتدريب والشهادات", "موعد إتمام التدريب", "تدريب غير مكتمل", "تنتهي الشهادة", "بوابتي"),
        ["zh"] = new("培训与证书提醒", "培训截止日期", "未完成的培训", "证书到期日期", "我的门户"),
        ["ja"] = new("研修と証明書に関するお知らせ", "研修期限", "未完了の研修", "証明書の有効期限", "マイポータル"),
        ["hi"] = new("प्रशिक्षण और प्रमाणपत्र अनुस्मारक", "प्रशिक्षण की अंतिम तिथि", "अधूरा प्रशिक्षण", "प्रमाणपत्र की समाप्ति", "मेरा पोर्टल")
    };
}
