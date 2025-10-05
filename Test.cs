using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace grote_opdracht
{
    class Test
    {
        private static int Increment = 1000;
        public static int Number = 1;
        public static void Start()
        {
            Console.WriteLine("New Test! Test " + Number);

            Program.TShift += Increment * Program.Random.Next(0, 2) * 2 - 1;
            Program.TRemove += Increment * Program.Random.Next(0, 2) * 2 - 1;
            Program.TAdd += Increment * Program.Random.Next(0, 2) * 2 - 1;
            Program.alphaShift = 0.999999998;
            Program.alphaRemove = 0.999999993;
            Program.alphaAdd = 0.999999999;
            Number++;
        }
    }
}
