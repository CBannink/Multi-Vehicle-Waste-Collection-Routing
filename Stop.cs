namespace grote_opdracht {

    //Stop is the class lowest in our datastructure hierarchy
    //It represents a single stop in the sequence of stops the truck takes
    //Stops are connected by Next and Prev pointers, and contain information like its Ledigingsduur
    //Stop also has a pointer PointtoOrder, which we use to find its neighbours (useful for stops with a frequency > 1)
    public class Stop : IIndexlogger
    {
        public int TotaalVolume
        { get; }
        public int MatrixID
        { get; }
        public int OrderID 
        { get; }
        public int LedigingsDuur
        { get; }
        public Run Run
        { get; set; }
        public Stop Next
        { get; set; }
        public Stop Prev
        { get; set; }
        public Order PointtoOrder { get; set; }
        public int Index { get; set; }
        public Stop(int totaalVolume, int matrixID, int ledigingsDuur, int orderID)
        {
            this.Run = null;
            this.TotaalVolume = totaalVolume;
            this.LedigingsDuur = ledigingsDuur;
            this.MatrixID = matrixID;
            this.OrderID = orderID;
            this.PointtoOrder = null;
            this.Index = -1;
        }
    }   
}
