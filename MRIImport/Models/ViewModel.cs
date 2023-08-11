using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;

namespace MRIImport.Models
{
    [IgnoreAntiforgeryToken(Order = 2000)]
    public class ViewModel : PageModel
    {

        [BindProperty]
        public IFormFile UploadedFile { get; set; }

        [BindProperty]
        public string ErrorMessage { get; set; }
       
        [BindProperty]
        public string ServerInfo { get; set; }

        [BindProperty]
        public string StatusMessage { get; set; }

        [BindProperty]
        public string MoreInfoMessage { get; set; }

        [BindProperty]
        public string MoreInfoSource { get; set; }
        [BindProperty]
        public string MoreInfoData { get; set; }

        [BindProperty]
        public List<ErrorLog> ErrorLog { get; set; }

        [BindProperty]
        public string UserId { get; set; }

        [BindProperty]
        public string Db { get; set; }

        [BindProperty]
        public string AppVersion{ get; set; }

        [BindProperty]
        public string SessionID { get; set; }

    }
}
