namespace Omnarium.Models
{
    public class GraphNode
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public int LinkCount { get; set; }
        public bool IsDragging { get; set; }
    }

    public class GraphEdge
    {
        public string FromId { get; set; }
        public string ToId { get; set; }
    }
}
