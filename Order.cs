namespace grote_opdracht {
    //Order contains each stops neighbours
    public class Order {
        public Stop[] Stops
        { get; set; }
        public Order(Stop[] nodes) {
            this.Stops = nodes;
        }
    }
}
