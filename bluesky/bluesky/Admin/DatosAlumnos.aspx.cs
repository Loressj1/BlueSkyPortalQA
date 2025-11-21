using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using static bluesky.models.DatosAlumnos;

namespace bluesky.Admin
{
    public partial class DatosAlumnos : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Mantener comportamiento de tu MasterPage
            var master = this.Master as bluesky.SiteMaster;
            if (master != null)
            {
                master.UsarMenuBasico = true;
                master.OcultarMenus = true;
            }

            // Ejecutar solo la primera vez que se carga la página (no en PostBack)
            if (!IsPostBack)
            {
                /*VerDatos();*/
            }
        }



        protected void gvCustomers_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCustomers.PageIndex = e.NewPageIndex;
            /* VerDatos(); */
        }



        /*

        public List<Datos1> consult = new List<Datos1>();
        private bool VerDatos()
        {
            consult = new List<Datos1>(); // Asegura que se limpie la lista
            string queryString = "SELECT persrut, perspatern, persmatern, persnombre, perssexo, persdvnro, persdirecc, persfono2, persfnacim FROM TRH015";
            using (OracleConnection connection = new OracleConnection(constr))
            {
                OracleCommand command = new OracleCommand(queryString, connection);
                connection.Open();
                OracleDataReader reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        Datos1 a = new Datos1();
                        a.persrut = Convert.ToString(reader[0] is DBNull ? 0 : reader[0]).Trim();
                        a.perspatern = Convert.ToString(reader[1] is DBNull ? 0 : reader[1]).Trim();
                        a.persmatern = Convert.ToString(reader[2] is DBNull ? 0 : reader[2]).Trim();
                        a.persnombre = Convert.ToString(reader[3] is DBNull ? 0 : reader[3]).Trim();
                        a.perssexo = Convert.ToString(reader[4] is DBNull ? 0 : reader[4]).Trim();
                        a.persdvnro = Convert.ToString(reader[5] is DBNull ? 0 : reader[5]).Trim();
                        a.persdirecc = Convert.ToString(reader[6] is DBNull ? 0 : reader[6]).Trim();
                        a.persfono2 = Convert.ToString(reader[7] is DBNull ? 0 : reader[7]).Trim();
                        a.persfnacim = Convert.ToString(reader[8] is DBNull ? 0 : reader[8]).Trim();


                        consult.Add(a);
                    }
                    gvCustomers.DataSource = consult;
                    gvCustomers.DataBind();

                    return consult.Count > 0; // Devuelve true si hay datos
                }
                finally
                {
                    reader.Close();
                }
            }
        }
        */
    }
}