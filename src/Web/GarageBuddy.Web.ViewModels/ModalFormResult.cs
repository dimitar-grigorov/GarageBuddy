namespace GarageBuddy.Web.ViewModels
{
    using System.Text.Json.Serialization;

    public class ModalFormResult
    {
        public ModalFormResult()
        {
            IsValid = false;
            Html = string.Empty;
            RedirectUrl = string.Empty;
        }

        public ModalFormResult(bool isValid, string html, string redirectUrl = "")
        {
            this.IsValid = isValid;
            this.Html = html;
            this.RedirectUrl = redirectUrl;
        }

        [JsonPropertyName("isValid")]
        public bool IsValid { get; set; }

        [JsonPropertyName("html")]
        public string Html { get; set; }

        [JsonPropertyName("redirectUrl")]
        public string? RedirectUrl { get; set; }
    }
}
