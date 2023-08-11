using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public class MRIBudget : IMRITable
    {
        public string TableName { get { return "BUDGETS"; } }
        public int LineNumber { get; set; } 
        public string UpdateQuery { get; set; } 
        public void SetProperty(string propertyName, string value, int row, int col)
        {
            Type myType = typeof(MRIBudget);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string GetProperty(string propertyName)
        {
            var properties = typeof(MRIBudget)
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (property.Name == propertyName && property.CanRead)
                    return property.GetValue(this, null).ToString();
            }

            throw new ArgumentException("Can't find property");
        }

        public string PERIOD { get; set; } = "";
        public string ENTITYID { get; set; } = "";
        public string DEPARTMENT { get; set; } = "";
        public string ACCTNUM { get; set; } = "";
        public string BASIS { get; set; } = "";
        public string BUDTYPE { get; set; } = "";
        public string ACTIVITY { get; set; } = "";
        public string LASTDATE { get; set; } = "";
        public string USERID { get; set; } = "";
        public string LOCKED { get; set; } = "";
    }
}
