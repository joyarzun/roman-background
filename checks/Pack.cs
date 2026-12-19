using System;
namespace Roman {
    class Pack {
        [STAThread] static void Main() {
            Atlas.Build("Roman.jpg","Orion.tiles",p=>Console.Write(p+" "));
            using(var atlas=Atlas.Open("Orion.tiles"))
                Console.WriteLine("\nCreated {0} tiles",atlas.Count);
        }
    }
}
