using UnityEngine;

namespace TimberTower
{
    public sealed class JengaBlock : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public Renderer Visual { get; private set; }
        public int Row { get; set; }
        public int Slot { get; set; }
        public Vector3 Home { get; set; }
        MaterialPropertyBlock properties;
        public System.Action<JengaBlock,Collision> Impact;
        void OnCollisionEnter(Collision collision){Impact?.Invoke(this,collision);}
        public void Initialize(int row, int slot)
        {
            Body = GetComponent<Rigidbody>(); Visual = GetComponent<Renderer>();
            Row = row; Slot = slot; Home = transform.position;
            properties = new MaterialPropertyBlock();
        }
        public void Highlight(int state)
        {
            if (Visual == null) return;
            Visual.GetPropertyBlock(properties);
            properties.SetColor("_EmissionColor", state == 2 ? new Color(.22f,.13f,.035f) : state == 1 ? new Color(.075f,.10f,.12f) : Color.black);
            Visual.SetPropertyBlock(properties);
        }
    }
}
