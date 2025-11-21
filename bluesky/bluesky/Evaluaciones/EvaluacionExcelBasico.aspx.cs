using System;
using System.Configuration;
using System.Data;
using System.IO;
using System.Web.UI.WebControls;
using MySql.Data.MySqlClient;

// iText7
using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Pdf.Canvas;
using iText.IO.Image;
using Image = iText.Layout.Element.Image;
using iText.Kernel.Pdf.Extgstate;


namespace bluesky.StartCursos
{
    public partial class EvaluacionExcelBasico : System.Web.UI.Page
    {
        // Usa tu cadena de conexión actual
        private readonly string cs = ConfigurationManager
            .ConnectionStrings["MySqlConn"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            // === (OPCIONAL) COMPORTAMIENTO DE TU MASTERPAGE ===
            var master = this.Master as bluesky.SiteMaster;
            if (master != null)
            {
                master.UsarMenuBasico = true;
                master.OcultarMenus = true;
            }

            if (IsPostBack) return;

            // === VALIDAR SESIÓN SEGÚN TU LOGIN ===
            string usuarioId = Convert.ToString(Session["USUARIO_ID"]);

            // Si no hay USUARIO_ID, no hay login válido → ir a IniciarSesion
            if (string.IsNullOrEmpty(usuarioId))
            {
                Response.Redirect("~/IniciarSesion.aspx");
                return;
            }

            int cursoId = 1; // Excel Básico

            // 1) Validar máximo 3 intentos usando el RUT guardado en USUARIO_ID
            if (TieneMaxIntentos(usuarioId, cursoId))
            {
                ltlMensajeIntentos.Text =
                    "<div class='alert alert-danger text-center'>" +
                    "Ya has utilizado tus 3 intentos para este curso." +
                    "</div>";
                pnlEvaluacion.Visible = false;
                return;
            }

            // 2) Cargar preguntas + alternativas (AQUÍ VA)
            CargarPreguntasYAlternativas(cursoId);
            pnlEvaluacion.Visible = true;
        }

        private bool TieneMaxIntentos(string rut, int cursoId)
        {
            using (var cn = new MySqlConnection(cs))
            using (var cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM intento_evaluacion WHERE persrut=@rut AND curso_id=@curso", cn))
            {
                cmd.Parameters.AddWithValue("@rut", rut);
                cmd.Parameters.AddWithValue("@curso", cursoId);
                cn.Open();
                int count = Convert.ToInt32(cmd.ExecuteScalar());
                return count >= 3;
            }
        }

        private void CargarPreguntasYAlternativas(int cursoId)
        {
            DataTable dtAll = new DataTable();

            using (var cn = new MySqlConnection(cs))
            using (var cmd = new MySqlCommand(
                @"SELECT  p.pregunta_id,
                          p.texto        AS texto_pregunta,
                          a.alternativa_id,
                          a.texto        AS texto_alternativa,
                          a.es_correcta
                  FROM pregunta p
                  INNER JOIN alternativa a ON a.pregunta_id = p.pregunta_id
                  ORDER BY p.pregunta_id, a.alternativa_id;", cn))
            {
                cn.Open();
                using (var da = new MySqlDataAdapter(cmd))
                {
                    da.Fill(dtAll);
                }
            }

            // Guardamos todo en ViewState para corregir luego sin consultar BD
            ViewState["dtAll"] = dtAll;

            // Preguntas distintas
            DataView dvPreg = new DataView(dtAll);
            DataTable dtPreguntas = dvPreg.ToTable(true, "pregunta_id", "texto_pregunta");

            // Tomar solo 15 por si el día de mañana agregas más
            if (dtPreguntas.Rows.Count > 15)
            {
                DataTable dtTop15 = dtPreguntas.Clone();
                for (int i = 0; i < 15; i++)
                    dtTop15.ImportRow(dtPreguntas.Rows[i]);
                dtPreguntas = dtTop15;
            }

            rptPreguntas.DataSource = dtPreguntas;
            rptPreguntas.DataBind();
        }

        protected void rptPreguntas_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item &&
                e.Item.ItemType != ListItemType.AlternatingItem)
                return;

            HiddenField hfPreguntaId = (HiddenField)e.Item.FindControl("hfPreguntaId");
            RadioButtonList rblAlternativas = (RadioButtonList)e.Item.FindControl("rblAlternativas");

            DataTable dtAll = ViewState["dtAll"] as DataTable;
            int preguntaId = Convert.ToInt32(hfPreguntaId.Value);

            DataView dvAlt = new DataView(dtAll);
            dvAlt.RowFilter = "pregunta_id = " + preguntaId;

            rblAlternativas.DataSource = dvAlt;
            rblAlternativas.DataTextField = "texto_alternativa";
            rblAlternativas.DataValueField = "alternativa_id";
            rblAlternativas.DataBind();
        }

        protected void btnFinalizar_Click(object sender, EventArgs e)
        {
            string rut = Convert.ToString(Session["USUARIO_ID"]);
            if (string.IsNullOrEmpty(rut))
            {
                Response.Redirect("~/IniciarSesion.aspx");
                return;
            }

            int cursoId = 1;
            DataTable dtAll = ViewState["dtAll"] as DataTable;

            int totalPreguntas = rptPreguntas.Items.Count;
            int correctas = 0;

            // Revisar respuestas
            foreach (RepeaterItem item in rptPreguntas.Items)
            {
                RadioButtonList rblAlt =
                    (RadioButtonList)item.FindControl("rblAlternativas");

                if (rblAlt == null || string.IsNullOrEmpty(rblAlt.SelectedValue))
                    continue;

                int alternativaId = Convert.ToInt32(rblAlt.SelectedValue);

                DataRow[] filas = dtAll.Select("alternativa_id = " + alternativaId);
                if (filas.Length > 0)
                {
                    bool esCorrecta = Convert.ToInt32(filas[0]["es_correcta"]) == 1;
                    if (esCorrecta) correctas++;
                }
            }

            decimal porcentaje = totalPreguntas == 0
                ? 0
                : (correctas * 100m / totalPreguntas);

            bool aprobado = porcentaje >= 60m;

            // Guardar intento
            using (var cn = new MySqlConnection(cs))
            using (var cmd = new MySqlCommand(
                @"INSERT INTO intento_evaluacion
                  (persrut, curso_id, fecha, puntaje, num_correctas, aprobado)
                  VALUES (@rut, @curso, NOW(), @puntaje, @numc, @aprob)", cn))
            {
                cmd.Parameters.AddWithValue("@rut", rut);
                cmd.Parameters.AddWithValue("@curso", cursoId);
                cmd.Parameters.AddWithValue("@puntaje", porcentaje);
                cmd.Parameters.AddWithValue("@numc", correctas);
                cmd.Parameters.AddWithValue("@aprob", aprobado ? 1 : 0);
                cn.Open();
                cmd.ExecuteNonQuery();
            }

            // Mostrar resultado
            pnlEvaluacion.Visible = false;
            pnlResultado.Visible = true;

            ltlResultado.Text = string.Format(
                "<p>Respuestas correctas: <strong>{0}/{1}</strong></p>" +
                "<p>Puntaje: <strong>{2:0.00}%</strong></p>" +
                "<p>Estado: <strong style='color:{3};'>{4}</strong></p>",
                correctas, totalPreguntas, porcentaje,
                aprobado ? "green" : "red",
                aprobado ? "APROBADO" : "NO APROBADO");

            // ← Mostrar / ocultar botón de certificado según resultado
            btnCertificado.Visible = aprobado;
        }

        protected void btnVolverCursos_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Cursos.aspx");
        }

        // =======================
        //  NUEVO: OBTENER NOMBRE COMPLETO
        // =======================
        private string ObtenerNombreCompleto(string rut)
        {
            using (var cn = new MySqlConnection(cs))
            using (var cmd = new MySqlCommand(
                @"SELECT persnombre, perspatern, persmatern
                  FROM usuario
                  WHERE persrut = @rut;", cn))
            {
                cmd.Parameters.AddWithValue("@rut", rut);
                cn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        string nombres = Convert.ToString(dr["persnombre"]);
                        string apPat = Convert.ToString(dr["perspatern"]);
                        string apMat = Convert.ToString(dr["persmatern"]);
                        return string.Format("{0} {1} {2}", nombres, apPat, apMat).Trim();
                    }
                }
            }
            return null;
        }

        // =======================
        //  NUEVO: DESCARGAR CERTIFICADO (iText7)
        // =======================
        protected void btnCertificado_Click(object sender, EventArgs e)
        {
            string rut = Convert.ToString(Session["USUARIO_ID"]);
            if (string.IsNullOrEmpty(rut))
                return;

            string nombreCompleto = ObtenerNombreCompleto(rut);
            if (string.IsNullOrWhiteSpace(nombreCompleto))
                nombreCompleto = "Alumno";

            string nombreCurso = "Excel Básico";

            using (var ms = new MemoryStream())
            {
                PdfWriter writer = new PdfWriter(ms);
                PdfDocument pdf = new PdfDocument(writer);

                // Colores más marcados
                Color colorBorde = new DeviceRgb(13, 110, 253);   // azul
                Color colorTexto = new DeviceRgb(33, 37, 41);     // casi negro
                Color colorDetalle = new DeviceRgb(108, 117, 125);  // gris para detalles

                // Crear página y documento
                PdfPage page = pdf.AddNewPage(PageSize.A4);
                Document document = new Document(pdf, PageSize.A4);
                document.SetMargins(80, 60, 80, 60);

                // ====== MARCA DE AGUA ======
                Rectangle pageSize = page.GetPageSize();
                string rutaMarcaAgua = Server.MapPath("~/images/LOGO-BLUESKY.png");

                if (File.Exists(rutaMarcaAgua))
                {
                    ImageData marcaAguaData = ImageDataFactory.Create(rutaMarcaAgua);

                    float centerX = pageSize.GetWidth() / 2;
                    float centerY = pageSize.GetHeight() / 2;

                    // Dibujar imagen semitransparente
                    PdfCanvas canvasWatermark = new PdfCanvas(page.NewContentStreamBefore(), page.GetResources(), pdf);
                    canvasWatermark.SaveState();

                    PdfExtGState gs1 = new PdfExtGState().SetFillOpacity(0.10f);
                    canvasWatermark.SetExtGState(gs1);

                    float marcaAncho = 300;
                    float marcaAlto = 300;

                    // 👇 ESTA ES LA LÍNEA CORRECTA EN ITEXT 7
                    canvasWatermark.AddImageWithTransformationMatrix(
                        marcaAguaData,
                        marcaAncho, 0,                 // escala en X
                        0, marcaAlto,                  // escala en Y
                        centerX - (marcaAncho / 2),    // traslación X
                        centerY - (marcaAlto / 2)      // traslación Y
                    );

                    canvasWatermark.RestoreState();
                }

                // ====== MARCO EXTERIOR ======
                PdfCanvas canvas = new PdfCanvas(page);
                float margin = 30;

                canvas.SetLineWidth(2)
                      .SetStrokeColor(colorBorde);
                canvas.Rectangle(
                    margin,
                    margin,
                    pageSize.GetWidth() - margin * 2,
                    pageSize.GetHeight() - margin * 2);
                canvas.Stroke();

                // ================= CONTENIDO =================

                // Empresa
                document.Add(
                    new Paragraph("BlueSky Financial")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(18)
                        .SetFontColor(colorBorde)
                );

                document.Add(new Paragraph("\n"));

                // Título
                document.Add(
                    new Paragraph("CERTIFICADO DE APROBACIÓN")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(22)
                        .SetFontColor(colorTexto)
                );

                document.Add(new Paragraph("\n"));

                // Intro
                document.Add(
                    new Paragraph("Se certifica que")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(13)
                        .SetFontColor(colorDetalle)
                );

                // Nombre alumno
                document.Add(
                    new Paragraph(nombreCompleto.ToUpperInvariant())
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(20)
                        .SetFontColor(colorTexto)
                );

                document.Add(new Paragraph("\n"));

                // Texto curso
                document.Add(
                    new Paragraph("ha aprobado satisfactoriamente el siguiente curso:")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(13)
                        .SetFontColor(colorDetalle)
                );

                document.Add(
                    new Paragraph(nombreCurso)
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(18)
                        .SetFontColor(colorBorde)
                );

                document.Add(new Paragraph("\n"));

                // Descripción
                document.Add(
                    new Paragraph("Otorgado en reconocimiento a la correcta realización y aprobación de la evaluación final del programa de formación impartido por la plataforma de capacitación de BlueSky Financial.")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(11)
                        .SetFontColor(colorTexto)
                );

                document.Add(new Paragraph("\n"));

                // Fecha
                string fecha = DateTime.Now.ToString(
                    "dd 'de' MMMM 'de' yyyy",
                    new System.Globalization.CultureInfo("es-CL"));

                document.Add(
                    new Paragraph("Santiago de Chile, " + fecha)
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(11)
                        .SetFontColor(colorTexto)
                );

                document.Add(new Paragraph("\n\n\n"));

                // ===== FIRMA FICTICIA =====
                string rutaFirma = Server.MapPath("~/images/Firma-BLUESKY.jfif");
                if (File.Exists(rutaFirma))
                {
                    var imgData = ImageDataFactory.Create(rutaFirma);
                    var firmaImg = new Image(imgData)
                        .ScaleToFit(120, 60)
                        .SetHorizontalAlignment(HorizontalAlignment.CENTER);

                    document.Add(firmaImg);
                }
                else
                {
                    document.Add(
                        new Paragraph("______________________________")
                            .SetTextAlignment(TextAlignment.CENTER)
                            .SetFontSize(11)
                            .SetFontColor(colorTexto)
                    );
                }

                document.Add(
                    new Paragraph("Dirección Académica\nBlueSky Financial")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(11)
                        .SetFontColor(colorTexto)
                );

                document.Add(new Paragraph("\n"));

                // Pie
                document.Add(
                    new Paragraph("Este certificado ha sido emitido digitalmente por la plataforma de capacitación de BlueSky Financial.")
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetFontSize(9)
                        .SetFontColor(colorDetalle)
                );

                document.Close();

                byte[] bytes = ms.ToArray();
                Response.Clear();
                Response.ContentType = "application/pdf";
                Response.AddHeader("content-disposition", "attachment; filename=Certificado_ExcelBasico.pdf");
                Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                Response.BinaryWrite(bytes);
                Response.End();
            }
        }
    }
}
