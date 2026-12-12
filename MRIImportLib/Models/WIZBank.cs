using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
namespace MRILib.Models
{
    public class WIZBank : IMRITable
    {
        public string TableName => throw new NotImplementedException();



        public string GetProperty(string propertyName)
        {
            var properties = typeof(WIZBank)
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
            switch (propertyName)
            {
                case "Bank Accounts":
                    propertyName = "BANKACCT";
                    break;
                case "ENTITY":
                    propertyName = "ENTITYID";
                    break;
                case "NAME":
                    propertyName = "NAME";
                    break;
                case "GL #":
                    propertyName = "GLACCT";
                    break;
                case "Bank ID":
                    propertyName = "BANKID";
                    break;
                case "BANK":
                    propertyName = "BANK";
                    break;
                case "Account #":
                    propertyName = "ACCTNUM";
                    break;
                case "Cash Type":
                    propertyName = "CASHTYPE";
                    break;
            }

            Type myType = typeof(WIZBank);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string BANKACCT { get; set; }
        public string ENTITYID { get; set; }
        public string NAME { get; set; }
        public string GLACCT { get; set; }
        public string BANKID { get; set; }
        public string BANK { get; set; }
        public string ACCTUNM { get; set; }
        public string CASHTYPE { get; set; }

        public string UpdateQuery { get; set; }
        public int LineNumber { get; set; }
    }
}
