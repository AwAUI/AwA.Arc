using System;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Qr;

/// <summary>Authentication type for a Wi-Fi QR code payload.</summary>
public enum QrWifiAuthentication
{
    Wpa,
    Wep,
    None,
}

/// <summary>Structured QR Code payload builders (Wi-Fi, TOTP 2FA, MailTo, Phone, SMS, Geo, vCard 3.0).</summary>
public static class QrPayload
{
    public static string WiFi(string ssid, string? password = null, QrWifiAuthentication authentication = QrWifiAuthentication.Wpa, bool isHidden = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(ssid);
        string auth = authentication switch
        {
            QrWifiAuthentication.Wpa => "WPA",
            QrWifiAuthentication.Wep => "WEP",
            QrWifiAuthentication.None => "nopass",
            _ => "WPA",
        };
        var sb = new StringBuilder(64);
        sb.Append("WIFI:T:").Append(auth).Append(";S:").Append(EscapeWifi(ssid)).Append(';');
        if (authentication != QrWifiAuthentication.None && !string.IsNullOrEmpty(password))
            sb.Append("P:").Append(EscapeWifi(password)).Append(';');
        if (isHidden) sb.Append("H:true;");
        sb.Append(';');
        return sb.ToString();
    }

    public static string Totp(string issuer, string accountName, string base32Secret, int digits = 6, int periodSeconds = 30, string algorithm = "SHA1")
    {
        ArgumentException.ThrowIfNullOrEmpty(issuer);
        ArgumentException.ThrowIfNullOrEmpty(accountName);
        ArgumentException.ThrowIfNullOrEmpty(base32Secret);
        string label = $"{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountName)}";
        var sb = new StringBuilder(128);
        sb.Append("otpauth://totp/").Append(label)
          .Append("?secret=").Append(Uri.EscapeDataString(base32Secret.Trim().Replace(" ", string.Empty, StringComparison.Ordinal)))
          .Append("&issuer=").Append(Uri.EscapeDataString(issuer));
        if (!string.Equals(algorithm, "SHA1", StringComparison.OrdinalIgnoreCase))
            sb.Append("&algorithm=").Append(Uri.EscapeDataString(algorithm.ToUpperInvariant()));
        if (digits != 6) sb.Append("&digits=").Append(digits.ToString(CultureInfo.InvariantCulture));
        if (periodSeconds != 30) sb.Append("&period=").Append(periodSeconds.ToString(CultureInfo.InvariantCulture));
        return sb.ToString();
    }

    public static string MailTo(string email, string? subject = null, string? body = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(email);
        var sb = new StringBuilder("mailto:");
        sb.Append(email);
        bool hasQuery = false;
        if (!string.IsNullOrEmpty(subject))
        {
            sb.Append("?subject=").Append(Uri.EscapeDataString(subject));
            hasQuery = true;
        }
        if (!string.IsNullOrEmpty(body))
        {
            sb.Append(hasQuery ? "&body=" : "?body=").Append(Uri.EscapeDataString(body));
        }
        return sb.ToString();
    }

    public static string Phone(string phoneNumber)
    {
        ArgumentException.ThrowIfNullOrEmpty(phoneNumber);
        return $"tel:{phoneNumber.Trim()}";
    }

    public static string Sms(string phoneNumber, string? message = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(phoneNumber);
        return string.IsNullOrEmpty(message) ? $"SMSTO:{phoneNumber.Trim()}" : $"SMSTO:{phoneNumber.Trim()}:{message}";
    }

    public static string Geo(double latitude, double longitude)
        => string.Create(CultureInfo.InvariantCulture, $"geo:{latitude:0.######},{longitude:0.######}");

    public static string VCard(string fullName, string? phone = null, string? email = null, string? organization = null, string? title = null, string? url = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(fullName);
        var sb = new StringBuilder(160);
        sb.AppendLine("BEGIN:VCARD");
        sb.AppendLine("VERSION:3.0");
        sb.Append("FN:").AppendLine(EscapeVCard(fullName));
        if (!string.IsNullOrEmpty(organization)) sb.Append("ORG:").AppendLine(EscapeVCard(organization));
        if (!string.IsNullOrEmpty(title)) sb.Append("TITLE:").AppendLine(EscapeVCard(title));
        if (!string.IsNullOrEmpty(phone)) sb.Append("TEL:").AppendLine(phone.Trim());
        if (!string.IsNullOrEmpty(email)) sb.Append("EMAIL:").AppendLine(email.Trim());
        if (!string.IsNullOrEmpty(url)) sb.Append("URL:").AppendLine(url.Trim());
        sb.Append("END:VCARD");
        return sb.ToString();
    }

    private static string EscapeWifi(string value)
    {
        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (c is '\\' or ';' or ',' or ':' or '"') sb.Append('\\');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string EscapeVCard(string value)
    {
        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            switch (c)
            {
                case '\\':
                case ';':
                case ',':
                    sb.Append('\\').Append(c);
                    break;
                case '\r':
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
}
