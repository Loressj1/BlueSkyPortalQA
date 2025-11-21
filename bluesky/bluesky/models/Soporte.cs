using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace bluesky.models
{
    public class Soporte
    {
        public class SoportePortal
        {
            public string id { get; set; }
            public string rut { get; set; }
            public string nombre { get; set; }
            public string problema { get; set; }
        }
    }
}
