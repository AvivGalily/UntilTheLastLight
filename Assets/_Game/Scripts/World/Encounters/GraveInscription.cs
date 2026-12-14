using UnityEngine;
namespace Game
{
    public sealed class GraveInscription:MonoBehaviour
    {
        public string person;
        public int born,died;
        public int Age=>died-born;
        public string Inscription=>$"IN MEMORY OF\n{person.ToUpperInvariant()}\n{born} — {died}\nAGED {Age} YEARS";
    }
}
