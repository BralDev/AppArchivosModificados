using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;

namespace AppArchivosModificados
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        // ---------------------------------------------------------------
        // Modelo de resultado
        // ---------------------------------------------------------------
        private class ArchivoResultado
        {
            public string RutaArchivo { get; set; }
            public string TipoAccion { get; set; }
        }

        // ---------------------------------------------------------------
        // Botón: Procesar
        // ---------------------------------------------------------------
        private void btnProcesar_Click(object sender, EventArgs e)
        {
            dgvResultado.Rows.Clear();

            string texto = txtEntrada.Text.Trim();
            if (string.IsNullOrEmpty(texto))
            {
                MessageBox.Show("Pegue el contenido copiado desde Team Explorer.",
                                "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var resultados = ProcesarTexto(texto);

            if (resultados.Count == 0)
            {
                MessageBox.Show("No se encontraron filas válidas en el texto pegado.",
                                "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            foreach (var r in resultados)
                dgvResultado.Rows.Add(r.RutaArchivo, r.TipoAccion);

            lblTotal.Text = $"Total archivos: {resultados.Count}";
            btnExportar.Enabled = true;
        }

        // ---------------------------------------------------------------
        // Botón: Exportar a Excel
        // ---------------------------------------------------------------
        private void btnExportar_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Excel (*.xlsx)|*.xlsx";
                dlg.FileName = "CambiosTFS";

                if (dlg.ShowDialog() != DialogResult.OK) return;

                ExportarExcel(dlg.FileName);
                MessageBox.Show("Excel exportado correctamente.", "Éxito",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ---------------------------------------------------------------
        // Lógica de parseo
        // ---------------------------------------------------------------
        private List<ArchivoResultado> ProcesarTexto(string texto)
        {
            var lista = new List<ArchivoResultado>();

            string[] lineas = texto.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            string rutaActual = "";

            foreach (string linea in lineas)
            {
                string lineaTrim = linea.Trim();

                // --------------------------------------------------
                // 1. Ignorar encabezado
                // --------------------------------------------------
                if (lineaTrim.StartsWith("Elementos de origen", StringComparison.OrdinalIgnoreCase))
                    continue;

                // Debe tener TAB (formato válido)
                if (!linea.Contains("\t"))
                    continue;

                string[] cols = linea.Split('\t');

                if (cols.Length < 2)
                    continue;

                string col0 = cols[0].Trim();
                string col1 = cols[1].Trim();

                // --------------------------------------------------
                // 2. Detectar RUTA (empieza con $)
                // --------------------------------------------------
                if (col0.StartsWith("$"))
                {
                    rutaActual = QuitarPrefijo(col0);
                    continue;
                }

                // --------------------------------------------------
                // 3. Detectar ARCHIVO
                // --------------------------------------------------

                bool tieneOrigen = !string.IsNullOrEmpty(col0);
                bool tieneDestino = !string.IsNullOrEmpty(col1);

                string nombreArchivo = tieneDestino ? col1 : col0;

                if (string.IsNullOrEmpty(nombreArchivo) || string.IsNullOrEmpty(rutaActual))
                    continue;

                string rutaArchivo = $"{rutaActual}/{nombreArchivo}";

                // --------------------------------------------------
                // 4. TipoAccion
                // --------------------------------------------------
                string tipoAccion;

                if (tieneOrigen && tieneDestino)
                    tipoAccion = "M";
                else if (!tieneOrigen && tieneDestino)
                    tipoAccion = "N";
                else if (tieneOrigen && !tieneDestino)
                    tipoAccion = "E";
                else
                    continue;

                lista.Add(new ArchivoResultado
                {
                    RutaArchivo = rutaArchivo,
                    TipoAccion = tipoAccion
                });
            }

            return lista;
        }

        // ---------------------------------------------------------------
        // Elimina los 2 primeros segmentos: $/Seg1/Seg2/ → lo que queda
        // ---------------------------------------------------------------
        private string QuitarPrefijo(string rutaTFS)
        {
            // Quitar el "$ /" inicial
            string ruta = rutaTFS.TrimStart('$', '/');

            // Dividir por '/'
            string[] partes = ruta.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

            // Quitar los 2 primeros segmentos
            if (partes.Length <= 2) return "";

            return string.Join("/", partes, 2, partes.Length - 2);
        }

        // ---------------------------------------------------------------
        // Exportar a Excel con ClosedXML
        // ---------------------------------------------------------------
        private void ExportarExcel(string ruta)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Cambios");

                // Color de cabecera #FFD966
                var colorCabecera = XLColor.FromHtml("#FFD966");

                // Cabecera
                ws.Cell(1, 1).Value = "RutaArchivo";
                ws.Cell(1, 2).Value = "TipoAccion";

                var rango = ws.Range(1, 1, 1, 2);
                rango.Style.Fill.BackgroundColor = colorCabecera;
                rango.Style.Font.Bold = true;
                rango.Style.Font.FontName = "Arial";
                rango.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                // Datos
                int fila = 2;
                foreach (DataGridViewRow row in dgvResultado.Rows)
                {
                    if (row.IsNewRow) continue;

                    ws.Cell(fila, 1).Value = row.Cells[0].Value?.ToString() ?? "";
                    ws.Cell(fila, 2).Value = row.Cells[1].Value?.ToString() ?? "";

                    ws.Row(fila).Style.Font.FontName = "Arial";
                    fila++;
                }

                // Ajustar ancho de columnas
                ws.Column(1).AdjustToContents();
                ws.Column(2).AdjustToContents();

                wb.SaveAs(ruta);
            }
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            // Limpiar TextBox
            txtEntrada.Clear();

            // Limpiar DataGridView
            dgvResultado.Rows.Clear();
        }
    }
}
