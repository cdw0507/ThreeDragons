using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ThreeDragons.UI;

public static class LuoyangCapture
{
    public static void CheckControls()
    {
        if (!Application.isPlaying) throw new System.InvalidOperationException("Play mode required");
        var host=new GameObject("Preview UI test",typeof(RectTransform));
        try {
            var panel=host.GetComponent<RectTransform>();
            panel.sizeDelta=new Vector2(1280,720);
            LuoyangView.Offer(panel);
            panel.Find("LuoyangPreview").GetComponent<Button>().onClick.Invoke();
            var modal=panel.Find("Luoyang");
            var image=modal.Find("View").GetComponent<RawImage>();
            if(!image.texture || image.texture.width<1) throw new System.Exception("Missing 3D viewport");
            int count=0;
            foreach(var control in modal.GetComponentsInChildren<Button>())
                if(control.name=="ViewControl"){control.onClick.Invoke();count++;}
            if(count!=4) throw new System.Exception("Missing camera controls");
            modal.Find("BackButton").GetComponent<Button>().onClick.Invoke();
            Debug.Log("Luoyang UI opened and controls invoked");
        } finally { Object.Destroy(host); }
    }

    [MenuItem("ThreeDragons/Capture Luoyang")]
    public static void Run()
    {
        var root=new GameObject("Preview");
        var old=RenderTexture.active;
        Texture2D shot=null;
        try {
            var rt=root.AddComponent<LuoyangView>().Build(1600,900);
            RenderTexture.active=rt;
            shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            shot.Apply();
            System.IO.Directory.CreateDirectory("Captures");
            System.IO.File.WriteAllBytes("Captures/Luoyang.png",shot.EncodeToPNG());
            Debug.Log("Luoyang preview saved");

        } finally {
            RenderTexture.active=old;
            if(shot) Object.DestroyImmediate(shot);
            Object.DestroyImmediate(root);
        }
    }
}
