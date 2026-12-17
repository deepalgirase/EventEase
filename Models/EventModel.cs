using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventEase.Models
{
    public class EventModel
    {
        public string EventName { get; set; }
        public string Venue { get; set; }
        public DateTime EventDate { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
    }

}
