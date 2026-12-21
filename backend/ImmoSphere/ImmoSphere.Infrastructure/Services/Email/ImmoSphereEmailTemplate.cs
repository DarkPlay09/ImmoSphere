using System.Net;
using MimeKit;
using MimeKit.Text;
using MimeKit.Utils;

namespace ImmoSphere.Infrastructure.Services.Email;

public static class ImmoSphereEmailTemplate
{
    private static readonly byte[] Logo = LoadLogo();

    internal static BodyBuilder CreateBody(string html, string? plainText = null)
    {
        var text = plainText ?? new HtmlToText { OutputLinkUrls = true }.Convert(html).Trim();
        var builder = new BodyBuilder { TextBody = $"{text}\n\nL’équipe ImmoSphere" };
        var logo = builder.LinkedResources.Add("logo-immosphere.png", Logo, new ContentType("image", "png"));
        logo.ContentId = MimeUtils.GenerateMessageId();

        builder.HtmlBody = $"""
            <!doctype html>
            <html lang="fr">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
            <body style="margin:0;padding:0;background-color:#f7f5fa;color:#1f1f24;font-family:Arial,Helvetica,sans-serif;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#f7f5fa;">
                <tr><td align="center" style="padding:28px 14px;">
                  <!--[if mso]><table role="presentation" width="560" cellpadding="0" cellspacing="0"><tr><td><![endif]-->
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background-color:#ffffff;border:1px solid #e7e2ea;border-top:4px solid #521453;border-radius:12px;">
                    <tr><td style="padding:14px 26px 8px;border-bottom:1px solid #e7e2ea;">
                      <img src="cid:{logo.ContentId}" width="164" alt="ImmoSphere" style="display:block;width:164px;max-width:100%;height:auto;color:#521453;font-size:20px;font-weight:bold;">
                    </td></tr>
                    <tr><td style="padding:22px 26px;font-size:16px;line-height:1.55;overflow-wrap:anywhere;">
                      {html}
                    </td></tr>
                    <tr><td style="padding:15px 26px;background-color:#f5f2f9;border-top:1px solid #e7e2ea;color:#4f434c;font-size:13px;line-height:1.5;">
                      L’équipe ImmoSphere
                    </td></tr>
                  </table>
                  <!--[if mso]></td></tr></table><![endif]-->
                </td></tr>
              </table>
            </body>
            </html>
            """;
        return builder;
    }

    public static string EmailChangeConfirmation(string code) => $"""
        <h1 style="margin:0 0 12px;color:#521453;font-size:24px;line-height:1.25;">Confirmez votre nouvelle adresse e-mail</h1>
        <p style="margin:0 0 18px;">Saisissez ce code à six chiffres dans votre profil ImmoSphere. Il est valable 10 minutes.</p>
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
          <tr><td align="center" style="padding:16px;background-color:#f5f2f9;border:1px solid #e7e2ea;border-radius:8px;color:#521453;font-family:Consolas,'Courier New',monospace;font-size:28px;font-weight:bold;line-height:1.2;letter-spacing:5px;">
            {WebUtility.HtmlEncode(code)}
          </td></tr>
        </table>
        <p style="margin:18px 0 0;color:#4f434c;font-size:14px;">Si vous n’avez pas demandé ce changement, vous pouvez ignorer ce message.</p>
        """;

    private static byte[] LoadLogo()
    {
        using var resource = typeof(ImmoSphereEmailTemplate).Assembly.GetManifestResourceStream("ImmoSphere.Email.Logo.png")
            ?? throw new InvalidOperationException("Le logo ImmoSphere est absent des ressources e-mail.");
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        return buffer.ToArray();
    }
}
