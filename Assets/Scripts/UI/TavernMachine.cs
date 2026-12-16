using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public sealed class TavernMachine : MonoBehaviour, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private static readonly Color Brass = new Color(.88f,.56f,.17f,.9f);
        private static readonly Color Gold = new Color(1,.78f,.32f,.85f);
        private static readonly Color Bronze = new Color(.45f,.22f,.085f,.65f);
        private static readonly Color Ink = new Color(.05f,.038f,.042f,.12f);
        private static readonly Color Jade = new Color(.035f,.29f,.24f,.45f);
        private static readonly Color Red = new Color(.66f,.065f,.045f,.6f);
        private static readonly Color Wood = new Color(.28f,.075f,.04f,.32f);
        private static readonly Color Ivory = new Color(.98f,.92f,.75f,.12f);
        private readonly List<UnityEngine.Object> _resources = new List<UnityEngine.Object>();
        private readonly Transform[] _drums = new Transform[3];
        private readonly Transform[] _lines = new Transform[3];
        private readonly MeshRenderer[,] _faces = new MeshRenderer[3,12];
        private readonly Text[] _numbers = new Text[12];
        private readonly Transform[] _pile = new Transform[91];
        private readonly Material[] _paints = new Material[6];
        private readonly Mesh[] _money = new Mesh[3];
        private Transform _stage, _slot, _wheel, _rotor, _ball, _arm;
        private Material _metal;
        private Camera _camera;
        private RenderTexture _target;
        private Text _meter;
        private Action _play, _reveal;
        private bool _roulette, _dragging, _dirty, _revealed;
        private float _time, _pull, _initialPull, _startAngle, _angle, _orbit, _finish;
        private int _paid, _pieces, _kind, _visible, _stops;
        private int[,] _grid;
        private int[] _rates;
        private string _receipt;
        private const float Tilt = 34;
        private const int Layer = 30;
        public bool Busy { get; private set; }

        private int _tier;
        private Color Trim { get { return _tier==0 ? Bronze : _tier==1 ? Brass : Gold; } }

        public void Initialize(Action play,int tier)
        {
            _tier=tier;
            _play = play;
            _metal = Own(new Material(Resources.Load<Shader>("TavernMetal")));
            _stage = new GameObject("Tavern miniature").transform;
            _stage.position = new Vector3(0, -20000, 0);
            _camera = Node(_stage, "Lens").gameObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.transform.localPosition = Vector3.back * 1100;
            _camera.orthographic = true;
            _camera.orthographicSize = 330;
            _camera.aspect = 720f / 660f;
            _camera.farClipPlane = 2000;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(.08f,.047f,.055f);
            _camera.cullingMask = 1 << Layer;
            _camera.useOcclusionCulling = false;
            _camera.allowHDR = false;
            _target = new RenderTexture(720,660,16);
            _camera.targetTexture = _target;
            GetComponent<RawImage>().texture = _target;
            _slot = Node(_stage, "Cabinet");
            _wheel = Node(_stage, "Table");
            _wheel.localRotation = Quaternion.Euler(Tilt,0,0);
            BuildSlot();
            BuildWheel();
            BuildMoney();
            _meter = Label("Payout", 21, 500, 40);
            SetWheel(false);
        }

        private T Own<T>(T resource) where T : UnityEngine.Object
        {
            _resources.Add(resource);
            return resource;
        }

        private static Transform Node(Transform parent, string label)
        {
            var t = new GameObject(label).transform;
            t.gameObject.layer = Layer;
            t.SetParent(parent, false);
            return t;
        }

        private Transform Part(Transform parent, string label, Mesh mesh)
        {
            var t = Node(parent, label);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _metal;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return t;
        }

        private Text Label(string content, int size, int w, int h)
        {
            Text label = UiFactory.CreateText(transform, "Dial", content, size,
                Color.white, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            label.fontStyle = FontStyle.Bold;
            label.rectTransform.sizeDelta = new Vector2(w,h);
            return label;
        }

        private void BuildSlot()
        {
            _slot.localPosition = Vector3.left * 36;
            var m = new TavernMesh();
            m.Box(0,0,50,580,632,90,Trim);
            m.Box(0,0,0,566,618,30,Wood);
            m.Box(0,61,-24,510,340,25,Ink);
            m.Box(0,248,-188,487,36,18,Wood);
            m.Box(0,-126,-188,487,31,18,Wood);
            m.Box(0,265,-200,476,60,26,Brass);
            m.Box(0,265,-220,465,50,18,_tier==0 ? Wood : Jade);
            for (int i = -1; i <= 1; i += 2)
            {
                m.Box(i*269,0,-40,22,590,45,Trim);
                if (_tier>0)
                {
                    m.Box(i*269,0,-70,7,578,15,Trim);
                    for (int j=-6;j<=6;j+=_tier==1 ? 3 : 1)
                    {
                        Vector3 p = new Vector3(i*269,j*44,-85);
                        m.Orb(p,10,Trim,6);
                        if (_tier==2)
                            m.Orb(p+Vector3.back*7,7,j%2==0 ? Red : Jade,6);
                    }
                }
                if (_tier==2)
                    for (int k=0;k<7;k++)
                        m.Box(0,i*(306-k*3),-75,506-k*4,2,8,k%2==0 ? Gold : Jade);
                m.Box(i*248,-216,-127,22,165,80,Bronze);
                m.Box(i*227,265,-80,5,41,12,Gold);
                m.Box(i*80,61,-199,11,320,15,Brass);
            }
            m.Box(0,-217,-106,470,150,24,Ink);
            m.Box(0,-157,-129,368,22,15,Bronze);
            m.Box(0,-160,-140,345,11,12,Ink);
            m.Box(0,-298,-270,516,27,38,Brass);
            m.Box(0,-282,-274,508,6,43,Gold);
            foreach (float y in new[] {-102f,224f})
            {
                m.Box(0,y,-199,510,19,14,Bronze);
                m.Box(0,y,-210,502,6,12,Gold);
            }
            m.Box(311,-2,0,61,64,52,Bronze);
            m.Orb(new Vector3(335,0,-24),31,Brass);
            Part(_slot,"Frame",Own(m.Build()));
            m = new TavernMesh();
            m.Box(0,104,0,16,208,16,Brass);
            m.Box(-3,104,-9,4,196,3,Gold);
            m.Box(0,182,0,32,27,32,Bronze);
            m.Orb(new Vector3(0,219,0),33,Red,24);
            _arm = Part(_slot,"Lever",Own(m.Build()));
            _arm.localPosition = new Vector3(335,0,-35);

            Sprite[] art = { MinigameFx.CoinSprite(), MinigameFx.DiamondSprite(),
                MinigameFx.StarSprite(), MinigameFx.LeafSprite(),
                MinigameFx.FlagSprite(), MinigameFx.DiceSprite() };
            for (int i = 0; i < art.Length; i++)
                _paints[i] = Own(new Material(_metal) { mainTexture = art[i].texture });
            _paints[1].color = new Color(.06f,.53f,.87f);
            _paints[2].color = new Color(.87f,.22f,.07f);
            _paints[3].color = new Color(.05f,.49f,.19f);
            _paints[4].color = new Color(.7f,.04f,.04f);
            _paints[5].color = new Color(.6f,.54f,.88f);
            m = new TavernMesh();
            for (int i = 0; i < 12; i++)
            {
                m.Drum(i*30,15,193,75,Bronze);
                m.Drum(i*30,14.65f,194,73,Ivory);
            }
            Mesh cylinder = Own(m.Build());
            m = new TavernMesh();
            m.Drum(0,11,196,39,new Color(1,1,1,.12f));
            Mesh face = Own(m.Build());
            m = new TavernMesh();
            for (int i = -1; i <= 1; i++)
            {
                m.Box(0,i*44,0,476,4,4,Gold);
                if (i != 0) m.Orb(new Vector3(i*238,0,0),8,Gold,6);
            }
            Mesh line = Own(m.Build());
            for (int col = 0; col < 3; col++)
            {
                _lines[col] = Part(_slot,"Payline",line);
                _lines[col].localPosition = new Vector3(0,61+(1-col)*93,-211);
                _lines[col].gameObject.SetActive(false);
                _drums[col] = Part(_slot,"Reel",cylinder);
                _drums[col].localPosition = new Vector3((col-1)*160,61,0);
                for (int j = 0; j < 12; j++)
                {
                    Transform t = Part(_drums[col],"Enamel",face);
                    t.localRotation = Quaternion.Euler(j*30,0,0);
                    _faces[col,j] = t.GetComponent<MeshRenderer>();
                    _faces[col,j].sharedMaterial = _paints[(j+col*2)%6];
                }
            }
        }

        private void BuildWheel()
        {
            var m = new TavernMesh();
            Vector3 o = Vector3.zero;
            m.Band(o,0,35,338,35,Wood);
            m.Band(o,338,35,338,87,Bronze);
            m.Band(o,338,87,344,94,Brass);
            m.Band(o,296,4,321,-28,Wood);
            m.Band(o,321,-28,335,-31,Trim);
            m.Band(o,335,-31,344,-20,Brass);
            m.Band(o,344,-20,344,94,Wood);
            m.Band(o,266,-5,296,4,_tier==0 ? Wood : Jade);
            if (_tier>0)
                for (int j=0;j<36;j+=_tier==1 ? 3 : 1)
                {
                    Vector3 p=TavernMesh.Polar(j*10)*328+Vector3.back*32;
                    m.Orb(p,8,Trim,6);
                    if (_tier==2) m.Orb(p+Vector3.back*6,6,j%2==0 ? Red : Jade,6);
                }
            m.Band(o,263,0,266,-5,Brass);
            Part(_wheel,"Bowl",Own(m.Build()));
            m = new TavernMesh();
            for (int i = 0; i < 12; i++)
            {
                float a = i*30-15;
                Color paint = i == 0 ? Jade : i%2 == 0 ? Ink : Red;
                m.Band(o,142,0,263,0,paint,a,30,10);
                m.Band(o,142,-3,263,-3,Brass,a,1,1);
                m.Band(o,211,0,214,-3,Gold,a,30,10);
                m.Band(o,144,-8,210,-8,Gold,a,1.4f,1);
                _numbers[i] = Label((i+1).ToString(),26,66,38);
            }
            m.Band(o,0,-67,138,-4,_tier==0 ? Wood : Jade);
            if (_tier==2)
                for (int j=0;j<24;j++)
                    m.Band(o,42,-52,131,-10,j%2==0 ? Gold : Brass,j*15,3,2);
            m.Band(o,138,-4,145,-9,Brass);
            m.Band(o,145,-9,148,0,Gold);
            m.Band(o,0,-99,24,-95,Gold);
            m.Band(o,24,-95,38,-47,Bronze);
            m.Box(0,0,-96,189,12,12,Brass);
            m.Box(0,0,-96,12,189,12,Brass);
            for (int i=0; i<4; i++)
                m.Orb(TavernMesh.Polar(i*90)*94 + Vector3.back*96,14,Gold,10);
            m.Orb(Vector3.back*108,24,Gold);
            _rotor = Part(_wheel,"Rotor",Own(m.Build()));
            m = new TavernMesh();
            m.Orb(o,16,Color.white);
            _ball = Part(_wheel,"Pearl",Own(m.Build()));
            PositionWheel(0,90,282);
        }

        private void PositionWheel(float angle, float orbit, float radius)
        {
            _angle = angle;
            _orbit = orbit;
            _rotor.localRotation = Quaternion.Euler(0,0,angle);
            _ball.localPosition = TavernMesh.Polar(orbit)*radius + Vector3.back*18;
            for (int i=0; i<12; i++)
            {
                Vector3 p = TavernMesh.Polar(angle+i*30)*238;
                _numbers[i].rectTransform.anchoredPosition = _wheel.localRotation * p;
            }
        }

        private void BuildMoney()
        {
            for (int i=0; i<3; i++)
            {
                var m = new TavernMesh();
                Color c = i == 0 ? new Color(.81f,.87f,.96f,.9f) : Gold;
                if (i == 2)
                {
                    m.Box(0,0,0,34,21,10,Brass);
                    m.Box(0,0,-6,30,18,3,Gold);
                    m.Box(0,0,-8,12,6,2,Bronze);
                }
                else
                {
                    Vector3 o = Vector3.zero;
                    m.Band(o,0,-3,12,-3,c,0,360,24);
                    m.Band(o,12,-3,15,-5,c,0,360,24);
                    m.Band(o,15,-5,15,4,c*.82f,0,360,24);
                    m.Band(o,0,4,15,4,c,0,360,24);
                    m.Box(0,0,-4,7,7,2,Bronze);
                }
                _money[i] = Own(m.Build());
            }
            for (int i=0; i<_pile.Length; i++)
            {
                _pile[i] = Part(_slot,"Treasure",_money[0]);
                _pile[i].gameObject.SetActive(false);
            }
        }

        public void SetWheel(bool wheel)
        {
            if (Busy) return;
            _roulette = wheel;
            _slot.gameObject.SetActive(!wheel);
            _wheel.gameObject.SetActive(wheel);
            foreach (Text n in _numbers) n.enabled = wheel;
            _meter.rectTransform.anchoredPosition = wheel
                ? new Vector2(0,-301) : new Vector2(-36,265);
            _meter.text = wheel ? "1 – 12" : "가로 3줄 균등 베팅   ·   레버를 당기세요";
            _meter.color = Gold;
            _pull = 0;
            _dragging = false;
            ClearPrize();
            _dirty = true;
        }

        private void ClearPrize()
        {
            foreach (Transform line in _lines) line.gameObject.SetActive(false);
            for (int i=0; i<_visible; i++) _pile[i].gameObject.SetActive(false);
            _visible = 0;
        }

        public void Spin(int[,] grid, int[] rates, int pocket, int bet, int paid,
            int repaid, Action reveal)
        {
            ClearPrize();
            Busy = true;
            _revealed = false;
            _dragging = false;
            _reveal = reveal;
            _time = 0;
            _stops = _sounded = 0;
            _grid = grid;
            _rates = rates;
            _paid = paid - repaid;
            _kind = bet >= 200 ? 2 : bet >= 50 ? 1 : 0;
            int unit = _kind == 2 ? TavernAccount.CoinsPerIngot : 1;
            _pieces = Mathf.Min(_pile.Length, Mathf.CeilToInt(_paid/(float)unit));
            _initialPull = _pull;
            _startAngle = Mathf.Repeat(_angle,360);
            _orbitStart = Mathf.Repeat(_orbit,360);
            _finish = _startAngle + 720 + Mathf.Repeat(270-pocket*30-_startAngle,360);
            _meter.text = "•••";
            _receipt = (_roulette ? (pocket+1) + "번   " : "")
                + "×" + (paid/(double)bet).ToString("0.##") + "   지급 " + paid.ToString("N0")
                + (repaid > 0 ? "   상환 " + repaid + "   수령 " + _paid : "");
        }

        private float _orbitStart;

        private void TurnWheel(float t)
        {
            float progress = 1 - (1-t)*(1-t);
            float angle = Mathf.Lerp(_startAngle,_finish,progress);
            float orbit = Mathf.Lerp(_orbitStart,-1170,progress);
            float drop = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,.94f,t));
            float lockIn = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,1,t));
            orbit += Mathf.DeltaAngle(orbit,270+angle-_finish)*lockIn;
            PositionWheel(angle,orbit,Mathf.Lerp(282,180,drop));
        }

        private void TurnReels()
        {
            _pull = _time < .23f ? Mathf.SmoothStep(_initialPull,1,_time/.23f)
                : Mathf.SmoothStep(1,0,(_time-.23f)/.49f);
            for (int col=0; col<3; col++)
            {
                float t = Mathf.Clamp01((_time-.159f)/(1.46f+col*.36f));
                float ease = t*t*(3-2*t);
                float degrees = 720*ease;
                _drums[col].localRotation = Quaternion.Euler(-degrees,0,0);
                if (_stops == col && degrees >= 134)
                {
                    for (int row=0; row<3; row++)
                        _faces[col,(13-row)%12].sharedMaterial = _paints[_grid[row,col]];
                    _stops++;
                }
                if (t == 1 && _sounded == col)
                {
                    SoundManager.Ensure().PlaySfx("clunk");
                    _sounded++;
                }
            }
        }

        private int _sounded;

        private void Pour(float elapsed)
        {
            int count = Mathf.Min(_pieces,1+Mathf.FloorToInt(elapsed*85));
            for (int i=0; i<count; i++)
            {
                Transform piece = _pile[i];
                if (i >= _visible)
                {
                    piece.GetComponent<MeshFilter>().sharedMesh = _money[_kind];
                    piece.gameObject.SetActive(true);
                }
                float age = elapsed-i/85f;
                if (age > .65f && age-Time.unscaledDeltaTime > .65f && i < _visible) continue;
                float t = Mathf.Clamp01(age/.38f);
                int index = (i*5+6)%13;
                int level = i/13;
                float x = (index-6)*34 + (level%2)*9 - 4;
                float y = -275 + level*13 + (index%3)*3
                    + (6-Mathf.Abs(index-6))*level*.6f;
                float bounce = Mathf.Clamp01((age-.38f)/.27f);
                float jump = Mathf.Abs(Mathf.Sin(bounce*2*Mathf.PI))*(1-bounce)*19;
                piece.localPosition = new Vector3(x*(.36f+.64f*t),
                    Mathf.Lerp(-160,y,t*t)+jump,-155-t*(65+index%3*13+level*2));
                piece.localRotation = Quaternion.Euler(58+360*(1-t)+jump,0,(i*37)%21-10);
            }
            _visible = count;
            int landed = Mathf.Clamp(1+Mathf.FloorToInt((elapsed-.38f)*85),0,_pieces);
            _meter.text = landed == _pieces ? _receipt :
                Mathf.RoundToInt(_paid*(landed/(float)_pieces)).ToString("N0");
        }

        private void LateUpdate()
        {
            if (Busy)
            {
                _time += Time.unscaledDeltaTime;
                float duration = _roulette ? 3.2f : 2.34f;
                if (!_revealed)
                {
                    if (_roulette) TurnWheel(Mathf.Clamp01(_time/duration));
                    else TurnReels();
                    if (_time >= duration)
                    {
                        _revealed = true;
                        _meter.text = _receipt;
                        if (!_roulette)
                            for (int r=0; r<3; r++) _lines[r].gameObject.SetActive(_rates[r]>0);
                        SoundManager.Ensure().PlaySfx(_paid > 0 ? "coin" : "clunk");
                    }
                }
                if (_revealed)
                {
                    if (!_roulette && _pieces>0) Pour(_time-duration);
                    if (_time >= duration + (_roulette || _pieces==0 ? 0 : .66f+_pieces/85f))
                    {
                        Busy = false;
                        _reveal?.Invoke();
                        _reveal = null;
                    }
                }
                _dirty = true;
            }
            else if (!_dragging && _pull>0)
            {
                _pull = Mathf.MoveTowards(_pull,0,Time.unscaledDeltaTime*3);
                _dirty = true;
            }
            if (!_dirty && _target.IsCreated()) return;
            _arm.localRotation = Quaternion.Euler(-8-126*_pull,0,0);
            _camera.Render();
            _dirty = false;
        }

        private Vector2 Local(PointerEventData e, Vector2 pos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform,pos,e.pressEventCamera,out Vector2 point);
            return point;
        }

        private bool OnHandle(PointerEventData e)
        {
            Vector2 p = Local(e,e.pressPosition);
            return !_roulette && !Busy && p.x>258 && p.y>100 && p.y<270;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (OnHandle(e) && !e.dragging) _play();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragging = OnHandle(e);
            if (_dragging) e.eligibleForClick = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _pull = Mathf.Clamp01((Local(e,e.pressPosition).y-Local(e,e.position).y)/310);
            _dirty = true;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            if (_pull >= .55f) _play();
        }

        private void OnEnable() { _dirty = true; }

        private void OnDestroy()
        {
            if (_camera != null) _camera.targetTexture = null;
            if (_stage != null) Destroy(_stage.gameObject);
            if (_target != null) { _target.Release(); Destroy(_target); }
            foreach (var resource in _resources) Destroy(resource);
        }
    }
}
