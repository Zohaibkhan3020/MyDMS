using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DMS.Domain.Entities
{
    public class WorkflowState
    {
        public int VaultID { get; set; }

        public int WorkflowID { get; set; }
        public int StateID { get; set; }

        public string StateName { get; set; }

        public string StateColor { get; set; }

        public bool IsInitial { get; set; }

        public bool IsFinal { get; set; }

        public int PositionX { get; set; }
        public int PositionY { get; set; } = 0;

        public int SortOrder { get; set; }
    }
}
