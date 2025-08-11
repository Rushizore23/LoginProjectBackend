    namespace PageLoginWeb.Models
{
    public class OtpEntry
    {
        public string NID { get; set; }
        public string OTP { get; set; }
        public DateTime ExpiryTime { get; set; }
    }
}
