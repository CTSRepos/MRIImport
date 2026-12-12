using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public class WIZEntity : IMRITable
    {
        public string TableName { get { return "ENTITY"; } }
        public string GetProperty(string propertyName)
        {
            var properties = typeof(WIZEntity)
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

            switch(propertyName)
            {
                case "PROJECT  #":
                    propertyName = "PROJID";
                    break;
                case "ENTITY                 #":
                    propertyName = "ENTITYID";
                    break;
                case "ENTITY NAME":
                    propertyName = "NAME";
                    break;
                case "BEGINNING PERIOD":
                    propertyName = "CURPED";
                    break;
                case "CM               Y OR N":
                    propertyName = "USESCM";
                    break;
                case "AP               Y OR N":
                    propertyName = "USESAP";
                    break;
                case "FED ID":
                    propertyName = "FEDID";
                    break;
            }

            Type myType = typeof(WIZEntity);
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
        public string FEDID { get; set; }
        public string UpdateQuery { get; set; }
        public int LineNumber { get; set; }
    }
}
