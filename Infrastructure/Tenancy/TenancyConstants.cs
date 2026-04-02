using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Tenancy
{
    public class TenancyConstants
    {
        public const string TenantIdName = "tenant";
        public const string DefaultPassword = "P@assw0rd@123";
        public const string FirstName = "Abdullah";
        public const string LastName = "Shah";
        public static class Root
        {
            public const string Id = "root";
            public const string Name = "Root";
            public const string Email = "admin.root@shahschool.com";
        }
    }
    
}
