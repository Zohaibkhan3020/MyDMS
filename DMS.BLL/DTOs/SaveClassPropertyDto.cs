using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DMS.BLL.DTOs
{
    public class SaveClassPropertyDto
    {
        public int VaultID { get; set; }

        public int ClassID { get; set; }

        public int ObjectTypeID { get; set; }

        public string ClassName { get; set; }

        public List<ClassPropertyDto> Properties { get; set; }
            = new List<ClassPropertyDto>();
    }
    public class ClassPropertyDto
    {
        public int PropertyID { get; set; }

        public int SortOrder { get; set; }

        public bool IsNameProperty { get; set; }

        public bool IsRequired { get; set; }
    }
}
