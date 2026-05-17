using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DMS.BLL.DTOs
{
    public class UserDto
    {
        public int UserID { get; set; }

        public string FullName { get; set; }

        public string Username { get; set; }

        public string Email { get; set; }

        public bool IsActive { get; set; }

        public DateTime? LastLogin { get; set; }

        public bool IsLocked { get; set; }
    }
}
