using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DMS.Domain.Entities
{
    public class WorkflowStateDto
    {
        public int StateID { get; set; }

        public int WorkflowID { get; set; }

        public string StateName { get; set; }

        public bool IsStart { get; set; }

        public bool IsEnd { get; set; }

        public int PositionX { get; set; }

        public int PositionY { get; set; }
    }
}
