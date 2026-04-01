namespace WcpBackend.Models
{
    // 1. Wadah pembungkus paling luar
    public class HoLoginResponse
    {
        public HoResult result { get; set; }
        public bool is_success { get; set; }
        public string message { get; set; }
    }

    // 2. Wadah bagian "result" yang menyimpan user dan token HO
    public class HoResult
    {
        public HoUser user { get; set; }
        public string token { get; set; }
        public string token_refresh { get; set; }
        public string token_expiration_temp { get; set; }
    }

    // 3. Wadah detail profil karyawan (Semua variabel dimasukkan sesuai JSON HO)
    public class HoUser
    {
        public string nrp { get; set; }
        public string name { get; set; }
        public string pos_title { get; set; }
        public string dstrct_code { get; set; }
        public string dstrct_desc { get; set; }
        public string dept_code { get; set; }
        public string dept_desc { get; set; }
        public string div_code { get; set; }
        public string div_desc { get; set; }
        public string superior_id { get; set; }
        public string work_loc_desc { get; set; }
        public string dir_desc { get; set; }
        public string sect_desc { get; set; }
        public string company_name { get; set; }
        public string company_id { get; set; }
        public string isactive { get; set; }
    }
}