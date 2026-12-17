using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public sealed class TavernMachine : MonoBehaviour, IPointerDownHandler, IPointerClickHandler,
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
        // Settled coins live for the lifetime of the table, including roulette visits.
        private readonly List<Vector3> _seats = new List<Vector3>();
        private readonly List<Transform> _pile = new List<Transform>();
        private int _baseCount;
        // This is the portion of personal gold represented by the tray, not a second account.
        public long TrayGold {get;private set;}
        private long _withdraw;
        private int _priorCount;
        private Text _tray;
        private bool _jackpot;
        private Material _lamps;
        private float _nextLight;
        private static readonly int ShowId=Shader.PropertyToID("_Festival");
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
        private int _paid, _pieces, _kind, _visible;
        readonly int[] prepared=new int[3];
        private int[,] _grid;
        private int[] _rates;
        private string _receipt;
        // Orthographic view at 25 degrees above the tabletop.
        private const float Tilt = 65;
        private Transform _winner;
        private float[] _multipliers;
        private Color[] _colors;
        private int _selected=-1;
        private const int Layer = 30;
        public bool Busy { get; private set; }
        public bool Jackpot => _jackpot;

        private int _tier;
        private Color Trim { get { return _tier==0 ? Bronze : _tier==1 ? Brass : Gold; } }

        public void Initialize(Action play,int tier)
        {
            _tier=tier;
            _play = play;
            OpenAudio();
            BuildCamera();
            _slot = Node(_stage, "Cabinet");
            BuildSlot();
            BuildWheel();
            BuildMoney();
            BuildLights();
            _tray=Label("Collected",16,440,32);
            _tray.rectTransform.anchoredPosition=new Vector2(-38,-309);
            _tray.gameObject.AddComponent<Outline>();
            _tray.color=new Color(1,.95f,.72f);
            ShowTray(0);
            _meter = Label("Payout", 21, 500, 40);
            SetWheel(false);
        }

        internal void InitializeCommerce(float[] payouts,Color[] colors)
        {
            _multipliers=payouts;
            _colors=colors;
            _tier=1;
            _roulette=true;
            OpenAudio();
            BuildCamera();
            BuildWheel();
        }

        internal void CommerceFrame(float angle,float orbit,float progress,int selected)
        {
            _selected=selected;
            PositionWheel(angle,orbit,Mathf.LerpUnclamped(282,180,progress));
            _dirty=true;
        }

        internal Vector2 PocketPosition(int index)
        {
            Vector3 local=TavernMesh.Polar(_angle+index*30)*180+Vector3.back*18;
            return _wheel.localRotation*local;
        }

        private void BuildCamera()
        {
            _metal = Own(new Material(Resources.Load<Shader>("TavernMetal")));
            _stage = new GameObject("Tavern miniature").transform;
            _stage.position = new Vector3(0, -20000, 0);
            _camera = Node(_stage, "Lens").gameObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.transform.localPosition = Vector3.back * 1100;
            _camera.orthographic = true;
            _camera.orthographicSize = 330;
            _camera.aspect = 720f / 660f;
            _camera.nearClipPlane=400;
            _camera.farClipPlane=1750;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(.08f,.047f,.055f,0);
            _camera.cullingMask = 1 << Layer;
            _camera.useOcclusionCulling = false;
            _camera.allowHDR = false;
            _target = new RenderTexture(720,660,16);
            _camera.targetTexture = _target;
            GetComponent<RawImage>().texture = _target;
            _wheel = Node(_stage, "Table");
            _wheel.localRotation = Quaternion.Euler(Tilt,0,0);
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
            // Stepped lacquer surround, backed by a wider cabinet at perspective depth.
            m.Box(0,0,-52,664,712,32,Wood);
            m.Box(0,302,-186,566,34,36,Trim);
            m.Box(0,301,-210,556,26,12,Jade);
            m.Box(0,-212,-99,548,214,32,new Color(.16f,.045f,.035f,.3f));
            m.Box(0,0,0,566,618,30,Wood);
            m.Box(0,61,-24,510,340,25,Ink);
            m.Box(0,248,-188,487,36,18,Wood);
            m.Box(0,-126,-188,487,31,18,Wood);
            m.Box(0,265,-200,476,60,26,Brass);
            m.Box(0,265,-220,465,50,18,_tier==0 ? Wood : Jade);
            for (int i = -1; i <= 1; i += 2)
            {
                m.Box(i*269,0,-176,55,606,46,Trim);
                m.Box(i*269,0,-201,41,592,12,Wood);
                m.Box(i*269,0,-208,30,586,8,Jade);
                for(int j=0;j<3;j++)
                    m.Box(i*(243+j*4),60,-211,2,329,6,j==1?Gold:Bronze);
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
            m.Box(0,208,-197,486,28,16,Wood);
            m.Box(0,-86,-197,486,30,16,Wood);
            foreach (float y in new[] {-76f,198f})
            {
                m.Box(0,y,-199,510,19,14,Bronze);
                m.Box(0,y,-210,502,6,12,Gold);
            }
            m.Box(343,-2,-40,74,53,46,Bronze);
            m.Orb(new Vector3(374,0,-58),31,Brass);
            m.Orb(new Vector3(374,0,-76),20,Gold);
            Part(_slot,"Frame",Own(m.Build()));
            m = new TavernMesh();
            m.Box(0,104,0,16,208,16,Brass);
            m.Box(-3,104,-9,4,196,3,Gold);
            m.Box(0,182,0,32,27,32,Bronze);
            m.Orb(new Vector3(0,219,0),33,Red,24);
            _arm = Part(_slot,"Lever",Own(m.Build()));
            _arm.localPosition = new Vector3(374,0,-58);
            _arm.localRotation=Quaternion.Euler(-8,12,0);

            art = new Sprite[]{ MinigameFx.CoinSprite(), MinigameFx.DiamondSprite(),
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
                if(i==0)continue;
                m.Box(0,i*44,0,476,4,4,Gold);
                m.Orb(new Vector3(i*238,0,0),8,Gold,6);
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
            m.Band(o,288,92,274,116,Ink);
            m.Band(o,274,116,279,124,Trim);
            m.Band(o,279,124,282,137,Wood);
            m.Band(o,282,137,287,142,Gold);
            m.Band(o,287,142,0,142,Bronze);
            m.Band(o,338,35,338,87,Bronze);
            m.Band(o,338,87,344,94,Brass);
            m.Band(o,296,4,321,-28,Wood);
            m.Band(o,321,-28,335,-31,Trim);
            m.Band(o,335,-31,344,-20,Brass);
            m.Band(o,344,-20,344,0,Ink);
            m.Band(o,344,0,344,5,Trim);
            m.Band(o,344,5,344,70,Wood);
            m.Band(o,344,70,344,76,Trim);
            m.Band(o,344,76,344,90,Ink);
            m.Band(o,344,90,341,94,Trim);
            for(int i=0;i<48;i++){
                Vector3 stud=TavernMesh.Polar(i*7.5f)*344+Vector3.forward*38;
                m.Orb(stud,i%4==0?7:3,i%4==0?Gold:Bronze,6);
            }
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
                Color paint = _colors!=null?_colors[i]:i == 0 ? Jade : i%2 == 0 ? Ink : Red;
                m.Band(o,142,0,263,0,paint,a,30,10);
                m.Band(o,142,-3,263,-3,Brass,a,1,1);
                m.Band(o,211,0,214,-3,Gold,a,30,10);
                m.Band(o,144,-8,210,-8,Gold,a,1.4f,1);
                string text=_multipliers==null?(i+1).ToString():_multipliers[i]==0?"0":"×"+_multipliers[i].ToString("0.#");
                _numbers[i]=Label(text,_multipliers==null?21:18,70,30);
                _numbers[i].gameObject.AddComponent<Outline>().effectColor=new Color(.05f,.02f,.01f,.85f);
            }
            m.Band(o,0,-67,138,-4,_tier==0 ? Wood : Jade);
            if (_tier==2)
                for (int j=0;j<24;j++)
                    m.Band(o,42,-52,131,-10,j%2==0 ? Gold : Brass,j*15,3,2);
            m.Band(o,138,-4,145,-9,Brass);
            m.Band(o,145,-9,148,0,Gold);
            m.Band(o,36,-49,28,-57,Bronze);
            m.Band(o,28,-57,28,-63,Brass);
            m.Band(o,28,-63,17,-67,Gold);
            m.Orb(Vector3.back*66,12,Gold);
            _rotor = Part(_wheel,"Rotor",Own(m.Build()));
            m = new TavernMesh();
            m.Band(o,148,-11,210,-11,Gold,-14,28,12);
            _winner=Part(_rotor,"Winning pocket",Own(m.Build()));
            m=new TavernMesh();
            m.Orb(o,15,new Color(1,1,1,.28f));
            _ball = Part(_wheel,"Pearl",Own(m.Build()));
            PositionWheel(0,23,282);
        }

        private void PositionWheel(float angle, float orbit, float radius)
        {
            _angle = angle;
            _orbit = orbit;
            _rotor.localRotation = Quaternion.Euler(0,0,angle);
            _winner.gameObject.SetActive(_selected>=0);
            if(_selected>=0)_winner.localRotation=Quaternion.Euler(0,0,_selected*30);
            float drop=Mathf.InverseLerp(280,180,radius);
            float bounce=Mathf.Sin(Mathf.PI*drop)*Mathf.Abs(Mathf.Sin(orbit*Mathf.Deg2Rad*6))*13;
            _ball.localPosition=TavernMesh.Polar(orbit)*radius+Vector3.back*(22+bounce);
            Vector3 ball=_wheel.localRotation*_ball.localPosition;
            var pan=new Vector3(ball.x*.30f,ball.y*.55f-38,0)*zoom;
            _camera.transform.localPosition=Vector3.back*1100+pan;
            if(activeColumn==0 && predictedPocket>=0)
                Preview(0,_wheel.TransformPoint(TavernMesh.Polar(angle+30*predictedPocket)*180+
                    Vector3.back*22),CityStick.Shape(),new Color(.48f,1,1),34+10*zoom);
            for (int i=0; i<12; i++)
            {
                Vector3 p = TavernMesh.Polar(angle+i*30)*238;
                _numbers[i].rectTransform.anchoredPosition = (_wheel.localRotation * p-pan)*(1+.32f*zoom);
                bool target=_selected<0 && i==predictedPocket;
                _numbers[i].color=i==_selected || target?Gold:
                    _selected<0 && i==originalPocket?Color.cyan:Color.white;
                _numbers[i].rectTransform.localScale=Vector3.one*(target?1.42f:1);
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
            // Build from the center out. Each new layer rests on the previous one.
            for(int row=0;row<12;row++)
                for(int k=0;k<15;k++){
                    int col=(k%2==0?1:-1)*((k+1)/2);
                    if(row+Math.Abs(col)>11)continue;
                    float x=col*30+Mathf.Sin(row*75+k*19)*6;
                    _seats.Add(new Vector3(x,-275+row*11+Mathf.Sin(k*4+row)*3,
                        -205-(k%3)*14-row*2));
                }
        }

        private void BuildLights()
        {
            var bulbs=new TavernMesh();
            var halos=new TavernMesh();
            void Lamp(float x,float y,float z,int index){
                var p=new Vector3(x,y,z);
                bulbs.Orb(p,9,Brass,6);
                bulbs.Orb(p+Vector3.back*5,7,Gold,6);
                halos.Face(p+Vector3.back*14,Vector3.right*34,Vector3.up*34,
                    new Color(index/48f,0,0,1));
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<13;j++)Lamp(side*269,(j-6)*44,-219,side<0?j:36-j);
                for(int j=0;j<11;j++){
                    if(side<0 && Math.Abs(j-5)<4)continue;
                    Lamp((j-5)*44,side>0?307:-295,side>0?-235:-296,side>0?13+j:47-j);
                }
            }
            // Single additive pass for all lamps, moving sparkles and the lever halo.
            for(int i=0;i<64;i++)
                halos.Face(new Vector3((i*173)%441-220,-260+(i*67)%115,-274),
                    Vector3.right*14,Vector3.up*14,new Color(i/64f,1,0,1));
            Part(_slot,"Sockets",Own(bulbs.Build()));
            _lamps=Own(new Material(Resources.Load<Shader>("TavernFestival")));
            Part(_slot,"Lights",Own(halos.Build())).GetComponent<MeshRenderer>().sharedMaterial=_lamps;
            var handle=new TavernMesh();
            handle.Face(new Vector3(0,219,-38),Vector3.right*68,Vector3.up*68,new Color(0,0,1,1));
            Part(_arm,"Ruby",Own(handle.Build())).GetComponent<MeshRenderer>().sharedMaterial=_lamps;
        }

        public void SetWheel(bool wheel)
        {
            if (Busy) return;
            _roulette = wheel;
            _camera.orthographic=wheel;
            _camera.backgroundColor=new Color(.08f,.047f,.055f,wheel?0:1);
            if(!wheel)_camera.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(330f/852f);
            _tray.enabled=!wheel;
            _jackpot=false;
            _revealed=false;
            _metal.SetVector(ShowId,Vector4.zero);
            _slot.gameObject.SetActive(!wheel);
            _wheel.gameObject.SetActive(wheel);
            foreach (Text n in _numbers) n.enabled = wheel;
            _meter.rectTransform.anchoredPosition = wheel
                ? new Vector2(0,-270) : new Vector2(-36,259);
            _meter.text = wheel ? "1 – 12" : "금색 패링 3회 성공 → 잭팟";
            _meter.color = Gold;
            _pull = 0;
            _dragging = false;
            ClearLines();
            _dirty = true;
        }

        private void ClearLines()
        {
            foreach (Transform line in _lines) line.gameObject.SetActive(false);
            _baseCount=_visible;
        }

        private void ShowTray(long amount)
        {
            _tray.text=(L.IsEnglish?"Tray   ":"기계 잔액   ")+amount.ToString("N0");
        }

        // The game has already debited the stake. Only the uncovered part comes
        // out of the tray. A failed bet never reaches this method.
        private void Reserve(int balanceAfterStake)
        {
            _priorCount=_visible;
            _withdraw=Math.Max(0L,TrayGold-Math.Max(0,balanceAfterStake));
            if(_withdraw==0)return;
            long left=TrayGold-_withdraw;
            _baseCount=left==0?0:Math.Max(1,(int)(_priorCount*left/TrayGold));
            TrayGold=left;
        }

        public void SyncBalance(int balance)
        {
            if(Busy||balance>=TrayGold)return;
            Reserve(balance);
            DrawWithdrawal(1);
            _dirty=true;
        }

        private void DrawWithdrawal(float elapsed)
        {
            if(_withdraw<=0)return;
            float progress=Mathf.Clamp01(elapsed/.87f);
            int count=_priorCount-_baseCount;
            for(int k=0;k<count;k++){
                int i=_priorCount-1-k;
                var coin=_pile[i];
                float t=Mathf.SmoothStep(0,1,(progress-.52f*k/Math.Max(1,count-1))/.48f);
                if(t>=1){coin.gameObject.SetActive(false);continue;}
                if(t<=0)continue;
                Vector3 p=_seats[i];
                var mouth=new Vector3(Mathf.Clamp(p.x*.55f,-140,140),-160,-149);
                coin.localPosition=Vector3.Lerp(p,mouth,t)+Vector3.back*(68*Mathf.Sin(t*Mathf.PI));
                coin.localRotation=Quaternion.Euler(58+300*t,0,12*Mathf.Sin(i+t*5));
            }
            ShowTray(TrayGold+(long)Math.Round(_withdraw*(1.0-progress)));
            if(progress>=1){
                _visible=_baseCount;
                _withdraw=0;
            }
        }

        public void Spin(int[,] grid, int[] rates, int pocket, int bet, int paid,
            int repaid,int balanceAfterStake, Action reveal, int intel=0, Action<int> settle=null,int might=0)
        {
            if(Busy)return;
            ClearLines();
            Reserve(balanceAfterStake);
            if(_roulette)DrawWithdrawal(1);
            Busy = true;
            _revealed = false;
            _dragging = false;
            _reveal = reveal;
            _settle=settle;
            _window=SpinControl.Duration(intel);
            AimSkill=Math.Max(intel,might);
            ClearControl();
            if(!_roulette)for(int col=0;col<3;col++){
                for(int face=0;face<12;face++)strip[col,face]=reelRandom.Next(_paints.Length);
                for(int row=0;row<3;row++)strip[col,(13-row)%12]=grid[row,col];
            }
            _pocket=pocket;
            _time = 0;
            _sounded=0;
            soundedCoins=0;
            SoundManager.Ensure().PlayImpact(_roulette?"launch":"handle",.65f);
            Array.Clear(prepared,0,3);
            _grid = grid;
            _rates = rates;
            Receipt(bet,paid,repaid);
            _initialPull = _pull;
            firstTurns=Turns(_initialPull);
            if(!_roulette)for(int col=0;col<3;col++)
                startOffset[col]=Mathf.DeltaAngle(_drums[col].localEulerAngles.x,0);
            _startAngle = Mathf.Repeat(_angle,360);
            _orbitStart = Mathf.Repeat(_orbit,360);
            _selected=-1;
            _finish = _startAngle + 720 + Mathf.Repeat(270-pocket*30-_startAngle,360);
            _meter.text = _withdraw>0
                ? (L.IsEnglish?"From tray   −":"기계에서 판돈으로   −")+_withdraw.ToString("N0") : "•••";
        }

        internal void Receipt(int bet,int paid,int repaid)
        {
            _paid = Math.Max(0,paid-repaid);
            _jackpot=!_roulette && _paid>0 && Array.Exists(_rates,rate=>rate>=8);
            _kind = bet >= 200 ? 2 : bet >= 50 ? 1 : 0;
            // The mesh count is symbolic; the caption keeps the exact net receipts.
            _pieces=_roulette||_paid==0?0:_jackpot?104:
                Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(_paid)*1.7f),1,34);
            _receipt = (_roulette ? (_pocket+1) + "번   " : "")
                + "×" + (paid/(double)bet).ToString("0.##") + "   지급 " + paid.ToString("N0")
                + (repaid > 0 ? "   상환 " + repaid + "   수령 " + _paid : "");
        }

        Action<int> _settle;
        int _pocket;
        float _window;
        internal int AimSkill {get;set;}
        // Real seconds across the gold band, independent of reel speed and brake duration.
        internal static float AimSeconds(int stat)=>.4f+.006f*Mathf.Clamp(stat,0,100);

        Sprite[] art;
        readonly int[,] strip=new int[3,12];
        readonly System.Random reelRandom=new System.Random();
        SpinControl control;
        readonly int[] shifts=new int[3];
        readonly float[] offsets=new float[3];
        int activeColumn=-1, predictedPocket=-1, originalPocket=-1;
        float zoom;
        int focus;
        const float WheelEnd=3.2f;

        bool request;
        int used;
        float controlSpan,controlTime;
        RectTransform aimZone;
        bool perfect;
        int precisionSymbol;
        Text cue;
        RectTransform cursor;

        public void OnPointerDown(PointerEventData e)
        {
            if(!Busy && _multipliers==null)return;
            request=true;
            e.eligibleForClick=false;
        }

        internal void ClearControl()
        {
            control?.Hide();
            originalPocket=predictedPocket=-1;
            used=0;
            precisionSymbol=-1;
            request=false;
            if(cue)cue.gameObject.SetActive(false);
            activeColumn=-1;
            Array.Clear(shifts,0,3);
            Array.Clear(offsets,0,3);
            HidePrediction();
            Zoom(0);
        }

        void Zoom(float amount)
        {
            zoom=amount;
            var center=_roulette?Vector3.zero:new Vector3(-36+(focus-1)*160,61,0);
            _camera.transform.localPosition=Vector3.back*1100+center*(amount*.45f);
            _camera.orthographicSize=330/(1+.32f*amount);
            if(!_roulette)_camera.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(330f/(852f*(1+.29f*amount)));
        }

        // One shared, real-time control interval per reel or ball.
        internal float ControlStep(float time,float dt,float end,float duration,int col,int pocket,Func<float,float> wheelDistance=null)
        {
            float left=end-time;
            float ideal=_multipliers!=null?2.05f:_roulette?.79f:SpinControl.Span;
            float halfSpan=_multipliers!=null?.38f:_roulette?.19f:.145f;
            float error=(left-ideal)/halfSpan;
            bool pressed=request || Input.GetKeyDown(KeyCode.Space);
            request=false;
            if(activeColumn<0){
                bool ready=(used&(1<<col))==0 && Mathf.Abs(error)<=1;
                if(ready){
                    float sweep=(_roulette?1.5f:1.2f)+1.2f*Mathf.Clamp01(AimSkill/100f);
                    float band=AimSeconds(AimSkill)/sweep;
                    perfect=Mathf.Abs(error)<=band;
                    if(!cue){
                        cue=Label("",26,610,52);
                        cue.gameObject.AddComponent<Outline>().effectDistance=new Vector2(2,-2);
                        RectTransform Mark(Transform parent,string name,Color color,float width,float height){
                            var rect=UiFactory.CreatePanel(parent,name,color);
                            rect.sizeDelta=new Vector2(width,height);
                            rect.GetComponent<Image>().raycastTarget=false;
                            return rect;
                        }
                        var track=Mark(cue.transform,"Timing",new Color(.07f,.03f,.03f,.96f),418,14);
                        track.anchoredPosition=Vector2.down*28;
                        aimZone=Mark(track,"Perfect",Gold,124,10);
                        cursor=Mark(track,"Needle",Color.white,6,24);
                    }
                    aimZone.sizeDelta=new Vector2(410*band,10);
                    cue.rectTransform.anchoredPosition=Vector2.down*184;
                    cue.gameObject.SetActive(true);
                    cursor.anchoredPosition=Vector2.left*(error*205);
                    cue.color=perfect?Gold:Color.white;
                    cue.text=(_roulette?"룰렛":(col+1)+"열")+" 패링  ·  터치 / SPACE";
                    // Travel through the same final arc, but give the player real time to aim.
                    if(!pressed)return dt*(2*halfSpan/sweep);
                }else if(cue)cue.gameObject.SetActive(false);
                if(!ready || !pressed){
                    if(zoom>0)Zoom(Mathf.MoveTowards(zoom,0,dt*4));
                    return dt;
                }
                cue.gameObject.SetActive(false);
                used|=1<<col;
                controlSpan=left;

                // Slow the entire trajectory, including the unbraked coast.
                controlTime=duration*(1-.36f*Mathf.Abs(error))*(_roulette && _multipliers==null?1.8f:1f);
                if(!_roulette && perfect && precisionSymbol<0)precisionSymbol=strip[col,0];
            }
            if(left<=0){
                FinishControl(col);
                return dt;
            }
            if(control==null)control=new SpinControl(transform);
            activeColumn=focus=col;
            float fraction=Mathf.Clamp01(left/controlSpan);
            float tick=Mathf.Min(dt,fraction*controlTime);
            float next=Mathf.Max(0,fraction-tick/controlTime);
            float Distance(float remaining){
                if(!_roulette)return RemainingDegrees(remaining)/30;
                if(wheelDistance!=null)return wheelDistance(remaining);
                float ratio=remaining/WheelEnd;
                return (_finish-_startAngle+_orbitStart+1170)*ratio*ratio/30;
            }
            control.Tick(tick,fraction,next,Distance(left),_roulette,col,perfect);
            Zoom(Mathf.SmoothStep(0,1,(1-fraction)*controlTime/.17f));
            shifts[col]=control.Prediction;
            offsets[col]=control.Engaged?Distance(controlSpan*next)-control.Remaining:0;
            if(_roulette){
                originalPocket=pocket;
                predictedPocket=WheelResult(pocket);
                control.Pocket(_numbers[pocket].text,_numbers[predictedPocket].text);
            }else{
                for(int row=0;row<3;row++){
                    int original=strip[col,(13-row)%12];
                    int symbol=PredictedSymbol(col,row);
                    control.Symbol(row,art[original],_paints[original].color);
                    control.Symbol(3+row,art[symbol],_paints[symbol].color);
                }
            }
            if(fraction*controlTime-tick<.0001f){
                FinishControl(col);
                return left+.00001f;
            }
            return tick*controlSpan/controlTime;
        }

        int PredictedSymbol(int col,int row) =>
            perfect && row==1 ? precisionSymbol : strip[col,(13-row+shifts[col])%12];

        void FinishControl(int col)
        {
            offsets[col]=shifts[col];
            HidePrediction();
            control.Hide();
            activeColumn=-1;
            if(!_roulette && perfect){
                int face=(12+shifts[col])%12;
                strip[col,face]=precisionSymbol;
                _faces[col,face].sharedMaterial=_paints[precisionSymbol];
            }
            if(!_roulette)for(int row=0;row<3;row++)
                _grid[row,col]=strip[col,(13-row+shifts[col])%12];
        }

        internal int WheelResult(int original)=>(12+original-shifts[0])%12;
        internal float Motion(int col)=>offsets[col];

        readonly Image[] ghosts=new Image[3];

        void HidePrediction()
        {
            foreach(var image in ghosts)if(image)image.gameObject.SetActive(false);
        }

        void Preview(int row,Vector3 world,Sprite sprite,Color tint,float size)
        {
            if(!ghosts[row]){
                var rect=UiFactory.CreatePanel(transform,"StopPreview",Color.clear);
                var img=ghosts[row]=rect.GetComponent<Image>();
                img.raycastTarget=false;
                var outline=rect.gameObject.AddComponent<Outline>();
                outline.effectColor=new Color(1,.81f,.27f,.34f);
                outline.effectDistance=new Vector2(3,-3);
                outline.useGraphicAlpha=false;
                rect.SetSiblingIndex(transform.Find("SpinControl").GetSiblingIndex());
            }
            var ghost=ghosts[row];
            ghost.gameObject.SetActive(true);
            ghost.sprite=sprite;
            tint.a=.54f;
            ghost.color=tint;
            var point=_camera.WorldToViewportPoint(world);
            ghost.rectTransform.anchoredPosition=new Vector2((point.x-.5f)*720,(point.y-.5f)*660);
            ghost.rectTransform.sizeDelta=Vector2.one*size;
        }

        // All reels share the same speed and coast for the final 0.8 seconds.
        const float PullThreshold=.15f, Lead=.16f, Coast=.8f, TurnsPerSecond=2.5f;
        int firstTurns;
        readonly float[] startOffset=new float[3];
        static int Turns(float pull)=>pull<PullThreshold?3:Mathf.Clamp(Mathf.RoundToInt(6*pull),1,6);
        int Rotations(int col)=>firstTurns+3*col;
        float Stop(int col)=>Lead+Rotations(col)/TurnsPerSecond+Coast*.5f;
        float RemainingDegrees(float seconds)
        {
            float left=Mathf.Max(0,seconds);
            return 360*TurnsPerSecond*(left<Coast?left*left/(2*Coast):left-Coast*.5f);
        }

        float Advance(float dt)
        {
            if(_settle==null)return dt;
            if(_roulette)return ControlStep(_time,dt,WheelEnd,_window,0,_pocket);
            for(int col=0;col<3;col++){
                float end=Stop(col);
                if(_time<=end || activeColumn==col)
                    return ControlStep(_time,dt,end,_window,col,0);
            }
            if(zoom>0)Zoom(Mathf.MoveTowards(zoom,0,dt*4));
            request=false;
            return dt;
        }

        private float _orbitStart;

        private void TurnWheel(float t)
        {
            float progress = 1 - (1-t)*(1-t);
            float angle = Mathf.Lerp(_startAngle,_finish,progress);
            float orbit = Mathf.Lerp(_orbitStart,-1170,progress);
            float drop = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,.94f,t));
            float travel=_finish-_startAngle+_orbitStart+1170;
            float correction=30*Motion(0)/travel;
            angle+=(_finish-_startAngle)*correction;
            orbit-=(_orbitStart+1170)*correction;
            WheelAudio(angle,orbit,t);
            if(t>=1)_selected=WheelResult(_pocket);
            PositionWheel(angle,orbit,Mathf.Lerp(282,180,drop));
        }

        internal void WheelAudio(float angle,float orbit,float t)
        {
            var sound=SoundManager.Ensure();
            float previous=_orbit-_angle, current=orbit-angle;
            // Use actual relative travel per real second, including parry slow motion.
            float speed=Mathf.Clamp01(Mathf.Abs(current-previous)/Mathf.Max(.001f,Time.unscaledDeltaTime)/1300);
            sound.Motor(true,speed,t>=1?0:Mathf.Sqrt(speed));
            if(t>=1)sound.PlayImpact("socket",.68f);
            else if(t>.52f && Mathf.RoundToInt(previous/30)!=Mathf.RoundToInt(current/30))
                sound.PlayImpact("rail",Mathf.Lerp(.14f,.42f,t));
        }

        private void TurnReels()
        {
            _pull = _initialPull>=PullThreshold
                ? Mathf.SmoothStep(_initialPull,0,_time/.46f)
                : _time<Lead?Mathf.SmoothStep(0,.5f,_time/Lead):Mathf.SmoothStep(.5f,0,(_time-Lead)/.46f);
            for (int col=0; col<3; col++)
            {
                float left=Stop(col)-Mathf.Max(Lead,_time);
                float degrees=360*Rotations(col)-RemainingDegrees(left);
                degrees+=startOffset[col]*(1-Mathf.SmoothStep(0,1,(_time-Lead)/.2f));
                degrees+=30*Motion(col);
                if(activeColumn==col){
                    for(int row=0;row<3;row++){
                        int id=PredictedSymbol(col,row);
                        Preview(row,_drums[col].position+new Vector3(0,(1-row)*97,-190),art[id],_paints[id].color,88+20*zoom);
                    }
                }
                _drums[col].localRotation = Quaternion.Euler(-degrees,0,0);
                // Preserve the visible strip. Replace each face only as it travels behind the drum.
                if(prepared[col]!=0xfff)for(int face=0;face<12;face++){
                    if((prepared[col]&(1<<face))!=0)continue;
                    if(left>0 && Mathf.Abs(Mathf.DeltaAngle(degrees,face*30))<83)continue;
                    _faces[col,face].sharedMaterial=_paints[strip[col,face]];
                    prepared[col]|=1<<face;
                }
                if (left <= 0 && _sounded == col)
                {
                    SoundManager.Ensure().PlayImpact("brake",.64f);
                    _sounded++;
                }
            }
        }

        private int _sounded, soundedCoins;
        static readonly string[] metals={"metal0","metal1","metal2"};

        private void Pour(float elapsed)
        {
            int count=Mathf.Min(_pieces,1+Mathf.FloorToInt(elapsed*85));
            for(int n=0;n<count;n++){
                int i=_baseCount+n;
                float age=elapsed-n/85f;
                if(i<_visible && age-Time.unscaledDeltaTime>.65f)continue;
                if(i==_pile.Count)_pile.Add(Part(_slot,"Treasure",_money[0]));
                var piece=_pile[i];
                if(i>=_visible){
                    int kind=_jackpot?(n%11==0?2:1):_kind;
                    piece.GetComponent<MeshFilter>().sharedMesh=_money[kind];
                    piece.gameObject.SetActive(true);
                }
                // Once the tray is full, incoming pieces disappear behind the crest.
                bool overflow=i>=_seats.Count;
                int seat=overflow?_seats.Count-1-(n*7)%36:i;
                Vector3 end=_seats[seat];
                float t=Mathf.Clamp01(age/.38f);
                float bounce=Mathf.Clamp01((age-.38f)/.27f);
                float jump=Mathf.Abs(Mathf.Sin(bounce*Mathf.PI*2))*(1-bounce)*19;
                float arc=4*t*(1-t)*(_jackpot?55:18);
                piece.localPosition=new Vector3(Mathf.Lerp(end.x*.35f,end.x,t),
                    Mathf.Lerp(-159,end.y,t*t)+arc+jump,Mathf.Lerp(-158,end.z,t));
                piece.localRotation=Quaternion.Euler(58+360*(1-t)+jump,Mathf.Sin(i*13)*12,(i*37)%25-12);
                if(overflow && age>=.65f)piece.gameObject.SetActive(false);
            }
            _visible=_baseCount+count;
            int landed=Mathf.Clamp(1+Mathf.FloorToInt((elapsed-.38f)*85),0,_pieces);
            // The cascade contains 104 sample-spaced impacts at 85 Hz, including
            // a heavier ingot every eleventh piece. Never quantize them to frames.
            if(_jackpot){
                if(soundedCoins==0 && landed>0)SoundManager.Ensure().PlayImpact("cascade",.82f);
            }else{
                for(int n=soundedCoins;n<landed;n++)
                    SoundManager.Ensure().PlayImpact(metals[_kind],.35f/Mathf.Sqrt(landed-soundedCoins));
            }
            soundedCoins=landed;
            long shown=(long)_paid*landed/_pieces;
            _meter.text=(_jackpot?(L.IsEnglish?"JACKPOT   ":"잭팟   "):"")+
                (landed==_pieces?_receipt:"+"+shown.ToString("N0"));
            ShowTray(TrayGold+shown);
        }

        private void Illuminate()
        {
            float win=_revealed && _paid>0 ? Mathf.Clamp01(1-(_time-Stop(2))*.23f):0;
            var fx=new Vector4(Time.unscaledTime,win,_jackpot?win:0,Busy&&!_revealed?1:0);
            _lamps.SetVector(ShowId,fx);
            _metal.SetVector(ShowId,fx);
        }

        private void LateUpdate()
        {
            if (Busy)
            {
                float dt=Time.unscaledDeltaTime;
                float step=Advance(dt);
                _time+=step;
                if(!_roulette && !_revealed){
                    float speed=Mathf.Clamp01((Stop(2)-_time)/Coast)*Mathf.Clamp01(step/Mathf.Max(.001f,dt));
                    SoundManager.Ensure().Motor(false,speed,_time<Lead?0:speed*(3-_sounded)/3f);
                }
                if(_settle!=null){
                    if(activeColumn>=0 || zoom>0)_meter.text="";
                    else if(!_roulette && _sounded<3)_meter.text=(_sounded+1)+"열 · "+
                        (_time<Stop(_sounded)-SpinControl.Span?"패링 준비":"정지 중");
                    else _meter.text="•••";
                }
                if(_withdraw>0)DrawWithdrawal(_time);
                float duration = _roulette ? WheelEnd : Stop(2);
                if (!_revealed)
                {
                    if (_roulette) TurnWheel(Mathf.Clamp01(_time/duration));
                    else TurnReels();
                    if (_time >= duration)
                    {
                        if(activeColumn>=0)FinishControl(activeColumn);
                        if(cue)cue.gameObject.SetActive(false);
                        if(_roulette)_pocket=_selected;
                        Zoom(0);
                        var settle=_settle;
                        _settle=null;
                        settle?.Invoke(_pocket);
                        _revealed = true;
                        _meter.text = _receipt;
                        if (!_roulette)
                            for (int r=0; r<3; r++) _lines[r].gameObject.SetActive(_rates[r]>0);
                        if(_jackpot)SoundManager.Ensure().PlaySfx("win");
                        else if(_roulette && _paid>0)SoundManager.Ensure().PlayImpact("metal1",.42f);
                    }
                }
                if (_revealed)
                {
                    if (!_roulette && _pieces>0) Pour(_time-duration);
                    if (_time >= duration + (_roulette || _pieces==0 ? 0 : .66f+_pieces/85f))
                    {
                        if(!_roulette){
                            _visible=Math.Min(_visible,_seats.Count);
                            TrayGold+=_paid;
                        }
                        Busy=false;
                        var complete=_reveal;
                        _reveal=null;
                        complete?.Invoke();
                    }
                }
                _dirty = true;
            }
            else if (!_dragging && _pull>0)
            {
                _pull = Mathf.MoveTowards(_pull,0,Time.unscaledDeltaTime*3);
                _dirty = true;
            }
            if(!_roulette && !_dragging && !Busy)_time+=Time.unscaledDeltaTime;
            if(!_dirty && _target.IsCreated() && (_roulette||Time.unscaledTime<_nextLight))return;
            if(!_roulette){
                Illuminate();
                _nextLight=Time.unscaledTime+1f/20;
            }
            if(_arm)_arm.localRotation = Quaternion.Euler(-8-126*_pull,12,0);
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
            if(_roulette||Busy)return false;
            var center=_camera.WorldToViewportPoint(_arm.TransformPoint(0,219,0));
            var knob=new Vector2((center.x-.5f)*720,(center.y-.5f)*660);
            return Mathf.Abs(p.x-knob.x)<49 && p.y>knob.y-94 && p.y<knob.y+45;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (_play!=null && OnHandle(e) && !e.dragging) _play();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragging = OnHandle(e);
            if (_dragging) e.eligibleForClick = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;
            int before=Turns(_pull);
            _pull = Mathf.Clamp01((Local(e,e.pressPosition).y-Local(e,e.position).y)/310);
            if(before!=Turns(_pull))SoundManager.Ensure().PlayImpact("ratchet",.38f);
            _meter.text=_pull<PullThreshold?"조금 더 당기세요":$"회전 수   {Turns(_pull)} · {Turns(_pull)+3} · {Turns(_pull)+6}";
            _dirty = true;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            if (_pull >= PullThreshold) _play();
            if(!Busy)_meter.text="금색 패링 3회 성공 → 잭팟";
        }

        bool audioReady, tableOpen;
        void OpenAudio()
        {
            audioReady=true;
            if(!isActiveAndEnabled || tableOpen)return;
            SoundManager.Ensure().TableMusic(true);
            tableOpen=true;
        }

        private void OnEnable() { _dirty = true; if(audioReady)OpenAudio(); }

        private void OnDisable()
        {
            if(!tableOpen)return;
            tableOpen=false;
            if(!SoundManager.Instance)return;
            SoundManager.Instance.Motor(false,0,0);
            SoundManager.Instance.TableMusic(false);
        }

        private void OnDestroy()
        {
            if (_camera != null) _camera.targetTexture = null;
            if (_stage != null) { _stage.gameObject.SetActive(false); Destroy(_stage.gameObject); }
            if (_target != null) { _target.Release(); Destroy(_target); }
            foreach (var resource in _resources) Destroy(resource);
        }
    }
}
