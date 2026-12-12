using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public class MRIEntity : IMRITable
    {
        public string TableName { get { return "ENTITY"; } }
        public string GetProperty(string propertyName)
        {
            var properties = typeof(JCBudget)
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (property.Name == propertyName && property.CanRead)
                    return property.GetValue(this, null).ToString();
            }

            throw new ArgumentException("Can't find property");
        }

        public void SetProperty(string propertyName, string value, int row, int col)
        {
            Type myType = typeof(JCBudget);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string ENTITYID { get; set; }
        public string NAME { get; set; }
        public string CURPED { get; set; }
        public string MAXPD { get; set; }
        public string USESCM { get; set; }
        public string USESAP { get; set; }
        public string PROJID { get; set; }
        public string UpdateQuery { get; set; }
        public int LineNumber { get; set; }
    }
}
