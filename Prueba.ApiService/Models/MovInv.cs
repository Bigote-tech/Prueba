namespace Prueba.ApiService.Models
{
    public class MovInv
    {
        public int Id { get; set; }
        public int IdProducto { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public DateTime Fecha { get; set; }
        public string? Referencia { get; set; }
    }
}
