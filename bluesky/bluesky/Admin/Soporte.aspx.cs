using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using bluesky.models;
using static bluesky.models.Soporte;

namespace bluesky.Admin
{
    public partial class Soporte : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                DatosSoporte(); 
            }
        }

        string cs = ConfigurationManager.ConnectionStrings["MySqlConn"].ConnectionString;





        public List<SoportePortal> soporte = new List<SoportePortal>();
        private void DatosSoporte()
        {
            string queryString = "select id, rut, nombre, problema from contacto_soporte";

            using (MySqlConnection connection = new MySqlConnection(cs))
            {
                MySqlCommand command = new MySqlCommand(queryString, connection);
                connection.Open();
                MySqlDataReader reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        SoportePortal a = new SoportePortal();
                        a.id = Convert.ToString(reader[0] is DBNull ? 0 : reader[0]).Trim();
                        a.rut = Convert.ToString(reader[1] is DBNull ? 0 : reader[1]).Trim();
                        a.nombre = Convert.ToString(reader[2] is DBNull ? 0 : reader[2]).Trim();
                        a.problema = Convert.ToString(reader[3] is DBNull ? 0 : reader[3]).Trim();

                        soporte.Add(a);
                    }

                    gvCustomers.DataSource = soporte;
                    gvCustomers.DataBind();
                }
                finally
                {
                    reader.Close();
                }
            }
        }
        protected void gvCustomers_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.TableSection = TableRowSection.TableHeader;
            }
        }

    }
}