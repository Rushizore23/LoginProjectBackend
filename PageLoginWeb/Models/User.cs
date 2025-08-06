using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;



namespace PageLoginWeb.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string NID { get; set; }
        public string Password { get; set; }
    }
}
