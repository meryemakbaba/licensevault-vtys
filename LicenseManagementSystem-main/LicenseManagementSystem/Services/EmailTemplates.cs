namespace LicenseManagementSystem.Services
{
    /// <summary>
    /// İki dilli (TR üstte / EN altta) HTML mail şablonu oluşturucu.
    /// </summary>
    public static class EmailTemplates
    {
        public static string Build(
            string trTitle,    string trGreeting, string trMessage, string trDetail, string trAction,
            string enTitle,    string enGreeting, string enMessage, string enDetail, string enAction,
            string color,      string icon)
        {
            return $"""
                <!DOCTYPE html>
                <html lang="tr">
                <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
                <body style="margin:0;padding:0;background:#f4f6f8;font-family:Arial,sans-serif;">
                  <table width="100%" cellpadding="0" cellspacing="0" style="background:#f4f6f8;padding:32px 0;">
                    <tr><td align="center">
                      <table width="580" cellpadding="0" cellspacing="0"
                             style="background:#ffffff;border-radius:10px;overflow:hidden;box-shadow:0 2px 12px rgba(0,0,0,.08);">

                        <!-- ════ BAŞLIK / HEADER ════ -->
                        <tr><td style="background:{color};padding:24px 32px;">
                          <p style="margin:0;font-size:22px;font-weight:700;color:#fff;">{icon} {trTitle}</p>
                          <p style="margin:4px 0 0;font-size:22px;font-weight:700;color:rgba(255,255,255,.80);">{enTitle}</p>
                          <p style="margin:8px 0 0;font-size:11px;color:rgba(255,255,255,.65);">LicenseVault — Otomatik Bildirim / Automated Notification</p>
                        </td></tr>

                        <!-- ════ TÜRKÇE BÖLÜM ════ -->
                        <tr><td style="padding:28px 32px 20px;">
                          <p style="margin:0 0 4px;font-size:11px;font-weight:700;letter-spacing:1px;color:{color};">🇹🇷 TÜRKÇE</p>
                          <p style="margin:0 0 12px;font-size:15px;color:#212121;">{trGreeting}</p>
                          <p style="margin:0 0 16px;font-size:15px;color:#424242;line-height:1.6;">{trMessage}</p>
                          <table width="100%" cellpadding="12" cellspacing="0"
                                 style="background:#f8f9fa;border-radius:6px;border:1px solid #e0e0e0;margin-bottom:16px;">
                            <tr><td style="font-size:13px;color:#616161;">{trDetail}</td></tr>
                          </table>
                          <p style="margin:0;font-size:14px;color:#616161;">{trAction}</p>
                        </td></tr>

                        <!-- ════ AYRAÇ ════ -->
                        <tr><td style="padding:0 32px;">
                          <table width="100%" cellpadding="0" cellspacing="0">
                            <tr>
                              <td style="border-top:1px dashed #ccc;"></td>
                              <td style="padding:0 12px;white-space:nowrap;font-size:10px;color:#bbb;">— English below —</td>
                              <td style="border-top:1px dashed #ccc;"></td>
                            </tr>
                          </table>
                        </td></tr>

                        <!-- ════ ENGLISH SECTION ════ -->
                        <tr><td style="padding:20px 32px 28px;">
                          <p style="margin:0 0 4px;font-size:11px;font-weight:700;letter-spacing:1px;color:{color};">🇬🇧 ENGLISH</p>
                          <p style="margin:0 0 12px;font-size:15px;color:#212121;">{enGreeting}</p>
                          <p style="margin:0 0 16px;font-size:15px;color:#424242;line-height:1.6;">{enMessage}</p>
                          <table width="100%" cellpadding="12" cellspacing="0"
                                 style="background:#f8f9fa;border-radius:6px;border:1px solid #e0e0e0;margin-bottom:16px;">
                            <tr><td style="font-size:13px;color:#616161;">{enDetail}</td></tr>
                          </table>
                          <p style="margin:0;font-size:14px;color:#616161;">{enAction}</p>
                        </td></tr>

                        <!-- ════ ALT BİLGİ / FOOTER ════ -->
                        <tr><td style="background:#f4f6f8;padding:14px 32px;border-top:1px solid #e0e0e0;">
                          <p style="margin:0;font-size:10px;color:#9e9e9e;">
                            Bu e-posta LicenseVault sistemi tarafından otomatik olarak gönderilmiştir. Lütfen yanıtlamayın.<br>
                            This email was sent automatically by LicenseVault. Please do not reply.
                          </p>
                        </td></tr>

                      </table>
                    </td></tr>
                  </table>
                </body>
                </html>
                """;
        }
    }
}
