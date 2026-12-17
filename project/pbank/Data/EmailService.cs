using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace PBank.Data
{
    public class EmailService
    {
        private readonly string _host;
        private readonly int _port;
        private readonly string _email;
        private readonly string _password;

        public EmailService(IConfiguration config)
        {
            _host = config["Smtp:Host"] ?? "smtp.gmail.com";
            _port = int.Parse(config["Smtp:Port"] ?? "587");
            _email = config["Smtp:Email"] ?? string.Empty;
            _password = config["Smtp:Password"] ?? string.Empty;
        }

        public async Task SendCode(string toEmail, string code)
        {
            // Если SMTP не настроен — просто пишем код в консоль (для локального теста)
            if (string.IsNullOrWhiteSpace(_password) ||
                _password.Contains("ВСТАВЬ"))
            {
                Console.WriteLine($"[DEV] Код подтверждения для {toEmail}: {code}");
                return;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("P-Bank", _email));
                message.To.Add(new MailboxAddress("", toEmail));
                message.Subject = "Код подтверждения P-Bank";

                message.Body = new TextPart("plain")
                {
                    Text = $"Здравствуйте!\n\nВаш код подтверждения для регистрации в P-Bank: {code}\n\nЕсли вы не регистрировались — просто проигнорируйте это письмо."
                };

                using var client = new SmtpClient();
                client.Timeout = 10000;
                client.CheckCertificateRevocation = false;

                await client.ConnectAsync(_host, _port, SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_email, _password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                Console.WriteLine($"[EMAIL] Код {code} отправлен на {toEmail}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR] Не удалось отправить письмо на {toEmail}: {ex.Message}");
                Console.WriteLine($"[DEV] Код подтверждения для {toEmail}: {code}");
            }
        }
    }
}