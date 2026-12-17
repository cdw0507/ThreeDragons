using System;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>도움말/튜토리얼 패널. 언어 설정에 따라 한국어/영어로 표시.</summary>
    public static class HelpView
    {
        public static RectTransform Show(RectTransform parent, Action onClose)
        {
            RectTransform root = UiFactory.CreateFullPanel(parent, "HelpPanel",
                new Color(0.07f, 0.07f, 0.09f, 0.97f));
            UiTransitions.PopIn(root, 0.28f);

            Text title = UiFactory.CreateText(root, "HelpTitle",
                L.Get("help_title"), 32, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(700f, 46f));
            title.rectTransform.pivot = new Vector2(0.5f, 1f);

            Button close = UiFactory.CreateButton(root, "HelpClose",
                L.Get("close"), 18, UiFactory.PanelLight,
                () =>
                {
                    UiTransitions.PopOutAndDestroy(root.gameObject);
                    if (onClose != null) onClose();
                });
            UiFactory.SetRect(close.GetComponent<RectTransform>(),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f),
                new Vector2(90f, 42f));
            UiFactory.CreateBackButton(root, () =>
            {
                UiTransitions.PopOutAndDestroy(root.gameObject);
                if (onClose != null) onClose();
            });

            RectTransform content = UiFactory.CreateScrollList(root, "HelpList");
            RectTransform listRoot = content.parent.parent.GetComponent<RectTransform>();
            listRoot.anchorMin = new Vector2(0.5f, 0f);
            listRoot.anchorMax = new Vector2(0.5f, 1f);
            listRoot.pivot = new Vector2(0.5f, 0.5f);
            listRoot.offsetMin = new Vector2(-440f, 30f);
            listRoot.offsetMax = new Vector2(440f, -110f);

            Text body = UiFactory.CreateText(content, "HelpBody",
                L.IsEnglish ? EnglishText : KoreanText, 19, UiFactory.TextMain);
            body.alignment = TextAnchor.UpperLeft;
            RectTransform brt = body.rectTransform;
            brt.sizeDelta = new Vector2(0f, 0f);
            LayoutElement layout = body.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 2300f;
            ContentSizeFitter fitter = body.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return root;
        }

        private const string KoreanText =
            "■ 목표\n" +
            "도시 120개 중 80% 이상을 점령하면 승리합니다. 전부 점령하면 천하통일입니다. " +
            "내 세력이 멸망하거나 다른 세력이 80% 이상을 장악하면 패배합니다.\n\n" +
            "■ 시작하기\n" +
            "새 게임에서 시나리오(190/200/208/220년)와 세력을 고른 뒤 시작 방식을 정합니다. " +
            "군주로 시작하거나, 그 세력 소속 장수 중 한 명을 골라 장수제로 시작하거나, " +
            "신무장(이름·성별·탄생년도·능력치)을 만들어 그 신무장으로 시작할 수 있습니다. " +
            "장수제에서는 상단에 내 장수가 ★로 표시되고, 내 장수가 있는 도시에서는 " +
            "[내 임무]에서 직접 수행하거나 자동으로 처리할 수 있습니다. 내 장수는 충성도가 100으로 고정되어 " +
            "이반하지 않으며, 세상을 떠나면 군주 모드로 이어갑니다. " +
            "작은 세력은 어렵지만 중립 도시를 흡수하며 키울 수 있습니다.\n\n" +
            "■ 턴 진행\n" +
            "한 턴은 한 달입니다. 전황 보고에서는 세력별로 공격과 수비 결과가 표시됩니다. 승자의 깃발이 뜬 뒤 다음 전투로 넘어가며 마지막에는 내 도시로 돌아옵니다. 내 행동을 마치고 상단의 [턴 종료]를 누르면 " +
            "AI 세력이 움직이고, 월말에 도시 수입에서 병력 유지비를 뺀 자금이 들어오며 " +
            "군주의 기본 목표는 장수가 적으면 장수 늘리기(수색·등용·포로 회유·포상 유지)가 우선이고, 도시 대비 장수가 포화되면 빈땅이나 다른 나라 도시를 빼앗는 확장이 목표가 되며, 칭왕 이후에는 황제가 목표라 주변국가 도시를 빼앗는 데 집중합니다. 장수가 부족한 소국 군주는 포로 중 회유시킨 장수에게 포상을 자주 해 유지하려 합니다. " +
            "병력이 조금씩 회복됩니다.\n\n" +
            "■ 이동과 공격\n" +
            "지도에서 내 도시를 선택하면 연결된 도시 목록이 뜹니다. " +
            "내 도시면 [이동], 남의 도시면 [공격], 동맹 도시면 공격할 수 없습니다. " +
            "출병 병력은 도시 병력의 2/3이고, 도시에서 가장 뛰어난 장수가 지휘합니다. " +
            "장수의 통솔·무력·지력이 높을수록, 병력이 많을수록 유리하며 " +
            "수비측은 성벽 보정을 받습니다. 이기면 도시를 점령합니다.\n\n" +
            "■ 내정\n" +
            "궁전이나 관청의 [담당자 배치]에서 임무를 배정합니다. 미지정 임무는 장수별 능력에 맞게 배치됩니다. " +
            "장수로 플레이할 때 [내 임무]를 누르면 직접 수행하거나 성공률을 확인하고 자동 수행할 수 있습니다. " +
            "남겨 둔 임무는 월말에 자동으로 처리합니다. 실패하면 비용과 기력은 소모하지만 공적은 얻지 못합니다. " +
            "기력이 남아 있다면 관청에서 다른 임무를 맡을 수 있습니다. 같은 도시의 같은 임무는 월 1회만 수행합니다. " +
            "개발도가 높을수록 수입과 병력 상한이 늘고, " +
            "민심이 높을수록 수입이 늘어납니다. 점령과 징병은 민심을 떨어뜨립니다. " +
            "자금은 명령, 등용, 외교 선물에 쓰입니다. 병력이 많으면 유지비도 커지니 " +
            "수입과 균형을 보세요.\n\n" +
            "■ 장수\n" +
            "도시 패널에서 장수를 누르면 나이와 충성도를 보고, 포상(충성도 상승)이나 " +
            "다른 내 도시로 이동시킬 수 있습니다. 충성도가 너무 낮으면 장수가 떠납니다. " +
            "장수는 나이가 들면 세상을 떠나고, 군주가 죽으면 후계자가 이어받습니다. " +
            "도시를 점령하면 수비 장수가 포로가 되기도 하며, 등용을 시도하거나 " +
            "석방할 수 있습니다.\n\n" +
            "■ 유지보수 구독과 병종\n" +
            "상단 [내정·병종]에서 정탐/치안/치수/훈련/자동개간/자동탐색/자동첩자/자동상업 구독을 켜고 끌 수 있습니다. " +
            "자동개간을 켜두면 미니게임을 하지 않아도 개간수치가 담당 정치 비례 상한까지 " +
            "매월 유지/상승해 쌀수입이 지켜집니다. 직접 개간을 고르면 팜 미니게임" +
            "(땅 고르기·씨앗 뿌리기·잡초 뽑기·물 주기)이 열리고, 잘하면 상한 95까지 " +
            "올라 수확 보너스도 받습니다. 비옥한 땅은 땅 고르기가 적고, 방치해 " +
            "개간수치가 낮아진 땅은 잡초가 무성합니다. 구독을 끄면 개간수치가 " +
            "매월 하락해 수입이 줄어듭니다. " +
            "구독료는 매월 도시 수와 개발도·병력에 비례해 나가고, 자동 처리는 수동 명령보다 " +
            "상한은 담당 장수 능력치에 비례합니다(정치·지력 100이면 개간·상업 상한 100, 능력치가 낮으면 상한도 낮음). 도시 패널에서 담당관을 지정할 수 있고, 지정하지 않으면 항목별 최고 장수가 자동 선정됩니다. 치안이 30 미만이면 도적이 침입하고, 재해가 " +
            "나면 수입이 줄어 치수 복구가 필요합니다. 병종 비율(보병/궁병/연노병/기마병/" +
            "중장기마병/투석거/충차)은 투자 비율이 그대로 구성 비율이 되며, 고급 병종은 " +
            "유지비 프리미엄이 들고 돈이 부족하면 보병으로 다운그레이드됩니다. " +
            "공성전에서는 장수와 근위 기마병이 성벽 아래 사각지대에서 보호받고, " +
            "나머지 기마병은 후방에서 대기하다 성문이 깨지면 돌입합니다. " +
            "투석거는 성벽을 허물고 충차는 성문을 부수며, 지력 높은 수비 장수는 " +
            "화염화살로 충차를 불태울 수 있습니다. 강·바다를 건너 공격하면 수전(배 위 전투)이 " +
            "되어 다리가 놓이기 전에는 궁병 사격만 오가고, 전투용 배 비율을 높이면 궁병이 " +
            "고지에 올라 더 세게 쏩니다. 기마병은 배 위에서 거의 쓸모가 없습니다.\n\n" +
            "■ 직접 지휘와 일기토\n" +
            "공격 시 자동전투와 직접 지휘를 고를 수 있습니다. 직접 지휘에서는 부대별 " +
            "진형/돌격 명령을 내리고, 일기토를 요청하면 장수를 직접 움직입니다. " +
            "통솔이 높을수록 보충병 도착과 진형 전환이 빠르고 진형을 갖추기 전 취약 구간이 짧습니다. " +
            "흘리기는 별도 버튼이 없습니다. 상대 손 공격은 손 버튼으로, 발 공격은 " +
            "발 버튼으로 닿기 직전 타이밍에 맞춰 누르면 흘려서 반격할 수 있습니다. " +
            "종류가 틀리면 헛스윙 경직으로 그대로 맞으니 예고 동작을 보고 누르세요. " +
            "필살기(J+K 짧게)는 기합과 대사가 나오는 컷인 뒤 짧은 준비 동작을 거쳐 발동합니다. " +
            "방어가 불가능해 엄폐나 무적으로도 막을 수 없고, 발동 직전 타이밍에 손 버튼으로 흘리기만 가능합니다. " +
            "맞으면 체력 절반 정도가 깎이고, 체력이 반 이하인 상태에서 맞으면 반갈죽 장면 후 쓰러집니다. " +
            "기력 소모가 크고 무력이 높을수록 발동이 빠르며 위력이 큽니다. AI도 필살기를 쓰고 흘리기를 시도합니다. " +
            "잡기 전용 입력은 없습니다. 상대가 공격 중이 아닐 때 이동으로 바짝 붙으면 " +
            "자동으로 잡은 상태가 되고, 그 상태에서 방향+공격으로 던질 수 있습니다. " +
            "상대가 무기를 휘두르거나 발차기 중일 때 붙으면 잡지 못하고 그 공격에 맞습니다. " +
            "정면 사거리에 들어가면 상대가 공격모션으로 전환하므로 정면으로 걸어 들어가 " +
            "잡는 것은 거의 안 됩니다. 공격이 끝난 틈이나 경직·만두 중일 때, 또는 " +
            "점프 등으로 측면/후방으로 돌아 붙으세요. 잡힌 쪽은 공격 " +
            "연타로 몸부림쳐 빠져나갈 수 있습니다. 던져진 장수는 날아가 병졸 부대에 부딪혀 충돌 피해를 " +
            "주고 본인도 낙하 피해를 입습니다. 무력 차이가 클수록 잡기 성공률이 달라집니다.\n\n" +
            "일기토와 후퇴전에서는 양측 병졸이 최대 100명 규모로 계속 투입됩니다. " +
            "무력이 높을수록 타격 범위와 위력, 이동 속도, 기력 상한이 커서 화살을 튕겨내고 " +
            "공격을 흘리며 처절하게 조종하면 1:100도 가능합니다. 커맨드 기술로 위+손 어퍼컷과 " +
            "점프 중 손 승룡권(짧은 무적)이 나갑니다. 반대로 아무 조작도 안 하고 가만히 있으면 " +
            "화살이 몸에 꽂혀 고슴도치가 되고 기력이 다 닳아 사로잡히거나 죽습니다. " +
            "적 병사를 빨리 처리하면 적 장수를 사로잡을 기회가 커집니다. " +
            "적 병졸을 쓰러뜨리면 일정 확률로 만두가 떨어져 주워 먹으면 기력과 체력이 조금 회복됩니다. " +
            "손과 발을 동시에 길게 누르면 기모으기 모션으로 기력을 회복하지만 그 동안 화살과 공격에 무방비라 " +
            "맞으면 회복이 끊기고 추가 피해를 입습니다. 자기 진영 후방 엄폐 지대에서는 궁수가 화살을 쏘지 못하니 " +
            "그곳에서 안전하게 기를 모으세요. AI 장수도 기력이 낮으면 만두를 노리거나 엄폐에서 기를 모읍니다. " +
            "오토로 맡겨도 무력 차이가 크면 1:100 역전 확률이 반영되고, 패스(자동 처리)는 항상 가능합니다.\n\n" +
            "■ 치안 타워디펜스와 공적·진급\n" +
            "도시 패널에서 치안 직접을 고르면 타워디펜스가 열립니다. 맵 크기는 " +
            "성 크기(중요도)에 맞고 강·산 같은 지형 모양이 반영됩니다. 도적이 " +
            "길을 따라 성문으로 몰려오면 병사 주둔지·화살탑·감시탑(인접 방어 " +
            "사거리/화력 보너스)을 배치해 막으세요. 피해 없이 막을수록 치안이 " +
            "크게 오르고(자동 상한은 담당 능력 비례, 수동 최대 95) 성과가 공적으로 쌓입니다. " +
            "무력이 높을수록 배치 포인트와 방어 화력이 오르고, 능력치가 부족해도 자금으로 배치 포인트와 전체 강화를 살 수 있고, 군주가 직접 수행하면 수도 금으로 낼 수 " +
            "있습니다. 개인돈은 월급·포상·수확 보너스로 쌓이고, 공적 구간마다 " +
            "종사→부장→교위→중랑장→장군→대장군으로 진급해 명령 능력 보너스와 " +
            "녹봉이 오릅니다. 새 게임에서는 시나리오 시기와 경력에 따라 공적이 다릅니다. 삼국 정립의 위·촉·오는 왕으로 시작합니다. 이미 행동한 장수, 이동 중인 장수, 포로와 환자를 제외한 AI 부하는 월말에 기력 50을 써서 보조 임무를 수행합니다. 성공하면 공적 2~3점을 받고 도시 수치는 분야별로 한 달에 최대 1 오릅니다. 칭왕 이상에서는 구품관인법이 적용돼 공적 수치로 직급 후보를 먼저 정하고, 후보가 정원(품계 안 자리는 장수수의 2/3, 높은 직급일수록 희소)보다 많으면 경쟁구도가 표시됩니다. 경쟁에서는 공적에 신뢰도를 더한 심사 점수 순으로 자리가 차므로 신뢰도가 낮으면 공적을 쌓아도 진급이 보류되고, 경쟁구도 장수는 신뢰도 저하를 막으려 약탈을 사실상 하지 않습니다. 1~9품은 월 500~100금, 무품은 60금입니다. 제후는 700금, 왕은 1,000금, 황제는 1,500금을 받습니다. 관청에서 군량 비축 목표를 정합니다. 주둔군 60명당 매월 쌀 1을 소비하고 3개월분 미만이면 자동 구매합니다. 목표를 넘긴 물량은 목표의 두 배까지 30%, 그 이상은 70%씩 자동 판매하며 지방 판매금의 10%는 수도로 보냅니다. 당월 군량이 부족하면 수도가 구매비를 지원합니다. 그래도 부족하면 병력과 민심이 감소합니다. 녹봉이 모자라면 충성도가 떨어지고, 3개월 연속 부족하면 충성도가 낮은 장수가 하야하거나 이적할 수 있습니다. 칭왕 이하 소국은 정원이 없어 경쟁 없이 공적만으로 진급하므로 신뢰도가 낮아도 막히지 않고, 그래서 약탈을 자제할 이유도 없습니다. 녹봉은 직급·품계와 직책(군주·군사·모사)에 따라 매월 지급되고, 개인돈이 예비금을 넘으면 무관은 사병을 늘리고 문관은 책을 사 모읍니다. 책은 고유능력치가 아니라 직접 미니게임에서만 실효 능력치를 올려주며(최대 +10) 자동 처리에는 효과가 없습니다. 사병은 직접 일기토에서 지거나 첩자 잠입에서 발각돼 도망칠 때 100명을 써서 한 번 재도전할 수 있는 보너스 기회입니다. 경험치로 오른 능력치는 장수 도감에서 고유값 뒤에 +2처럼 따로 표시됩니다. 개간 미니게임 성과도 공적에 반영됩니다. 공적은 그 군주/세력에 대한 공적이라 타국에 임관하면 이전 공적은 인정되지 않아 0으로 초기화되고 직급·경쟁구도도 처음부터 다시 계산됩니다. 다만 타국 인물을 등용으로 데려오면(등용·주점·탐색·포로 수감 중 등용 포함) 이전 공적의 절반을 인정받아 가져옵니다. 같은 세력으로 복귀하면(포로 석방 후 원소속 복귀 등) 공적은 유지됩니다.\n\n" +
            "■ 시장·주점·서원, 성과 등급·경험치\n" +
            "도시 패널에서 시장을 열면 장수 개인돈으로 유명 무기·명마·보물을 " +
            "살 수 있습니다. 무기는 일기토 화면에 반영되고 능력 보너스가 붙으며, " +
            "명마가 있으면 후퇴전에서 화살을 피하며 퇴각이 보장됩니다. " +
            "시장 상단 명품 장터에서 이번 달의 판매 도시를 확인하고 한 달에 한 도시를 방문할 수 있습니다. 직접 판매한 명품은 다음 달부터 상업이 발달한 다섯 도시를 순회합니다. 시장에서는 명품을 다른 아군 장수에게 선물해 친밀도·충성도를 올릴 수도 있고, 개인돈으로 사병을 모집할 수도 있습니다. 사병은 정예병으로 체력이 2라 정타 두 대를 맞아야 죽고, 기본 부대 편성 총원 안에서 사병 수만큼 일반 병사를 대체합니다(편성 총원은 늘지 않고, 편성을 넘는 사병은 출전하지 않습니다). 수동 전투에서는 금빛 장식의 정예 병졸로 표시됩니다. 배치 도시 치안 방어와 치안 타워디펜스 배치에도 기여하며, 월 유지비를 개인돈으로 냅니다(규모 누진: 1,000명 월6·5,000명 월50·10,000명 월150, 못 내면 부족분 비례 이탈). 상한은 계급·통솔에 비례해 최고 한 부대 규모 10,000명까지 채울 수 있지만 녹봉만으로는 오래 유지하기 어렵습니다. 재야 장수도 개인돈으로 사병을 모아, 사병이 일정 수 이상이면 빈도시를 거점으로 거병해 자기 세력을 세울 수 있습니다. 빈도시에는 후한 호족·지방세력의 방어 전용 민병대만 있어 공격하러 나오지 않지만, 30일 안에 이겨야 도시와 비축 군량을 인수할 수 있습니다. 도시 3곳 또는 서로 다른 주의 도시 2곳을 보유하면 칭왕할 수 있습니다. 도시 2곳과 전구옥새나 선양 명분이 있으면 제후도 바로 칭제할 수 있습니다. 왕이 되면 세력 내 여성 장수의 혼인을 조정할 수 있고, 혼인동맹으로 동맹을 강화할 수 있습니다. 동맹을 파기하고 곧바로 공격하면 모든 군웅이 적대감을 갖고 외교 신뢰도가 떨어집니다. 거짓 정보로 혼인을 파탄 내는 계략 이혼도 가능합니다. 주점에서는 " +
            "실제로 그 도시에 있는 장수만 만날 수 있습니다. 타세력 장수는 정찰이나 " +
            "명품 구입으로 실제 방문 중일 때만, 재야 장수는 연고지 근처일 때만 " +
            "나타납니다. 대화·술 대접으로 친밀도를 올리고 등용을 시도하세요. " +
            "무력이 지력보다 높은 장수는 주점에, 지력이 더 높은 장수는 서원에 자주 나타납니다. 조이스틱이나 방향키로 책장에 다가가 책을 고르세요. 일반 서적은 40종이며 새 책을 살 때 가격에 비례해 지력 경험치를 얻습니다. 독서는 매월 처음 기력을 회복할 때 최대 50을 채웁니다. 장수에게 도서를 선물하면 구입가에 따라 친밀도가 오릅니다. 친밀도가 변하면 머리 위에 하트 하나당 20점씩 잠시 표시됩니다. 같은 책을 가진 문관을 만나면 기본 호감도가 +30 오르고 서원 대화·등용에 반영됩니다. 고유능력치를 올리는 명품 서적 진본(손자병법 진본 등)은 비싸고 중요도 5 대도시 시장에 드물게만 진열됩니다. 주점에서는 주모를 눌러 술을 주문하거나 연회를 열고, 장수를 눌러 교류합니다. 연회를 열면 같은 세력 장수들의 친밀도·충성도를 규모(소·중·대)별로 한 번에 올릴 수 있고 도시 민심과 주최자 공적도 오르지만 비용이 크고 쿨다운이 3개월입니다. 친밀도는 등용 성공률과 혼인 제안에, 충성도는 이반 판정에 반영됩니다. AI 장수도 개인돈으로 사병 모집과 연회를 진행합니다. " +
            "딸이 있는 무장과 친밀도를 100 이상 쌓으면 그 성인 딸에게 정실/측실 혼인을 제안할 수 있어 신무장·일반무장도 부인을 얻을 수 있습니다. 제안은 확률로 성립하고(친밀도 초과분·매력·가문 관계·같은 세력 보정), 실패하면 친밀도가 떨어지고 6개월 쿨다운이 붙습니다. 내 하녀나 측실(첩)을 같은 세력 장수에게 정실/측실로 혼인 제안할 수도 있습니다(장수 상세에서 하녀·측실과 대상 선택, 정실은 제외). 상대가 수락하면 그 여성이 그 장수의 배우자가 되고(측실은 자녀 기록 유지) 두 장수 사이에 인척 관계가 생겨 친밀도와 충성도가 오르고 이반이 어려워집니다. 수락 확률은 하녀·측실의 매력·가사와 두 장수 친밀도, 상대 배우자 유무로 정해지고 거절하면 친밀도가 조금 떨어지며 6개월 쿨다운이 붙습니다. 군주는 장수 상세에서 부하의 명품을 몰수하거나 혼인 관계에서 배우자·성인 딸을 정실·측실·하인으로 들일 수 있습니다. 두 경우 모두 친밀도가 0이 되고 원한이 생깁니다. 가족을 데려가면 해당 장수는 모멸감으로 충성도가 급락하고 높은 확률로 적대 세력으로 이반하며, 가문 관계와 평판이 떨어지고 다른 장수 충성도도 소폭 하락합니다. " +
            "수동 미니게임 성과는 보통/우수/퍼펙트 등급이 매겨지고, 퍼펙트급에서만 " +
            "경험치가 크게 쌓여 관련 능력치(개간=정치, 치안=통솔+무력, 탐색/첩자/상업=지력)가 실제로 오릅니다. " +
            "자동 처리는 경험치가 거의 오르지 않습니다. 탐색도 자동탐색 구독을 " +
            "켜면 수치로만 재야 장수 목격 확률이 유지되고, 직접 탐색을 고르면 " +
            "슬롯머신이 열립니다. 같은 무늬가 겹칠수록 개인돈을 많이 따고 " +
            "구경꾼이 모이며, 구경꾼이 많을수록 그중에서 재야 인물을 만날 " +
            "확률이 오릅니다. 베팅을 키우거나 추가 플레이를 살 수 있고, 군주가 직접 탐색하면 수도 금으로 걸 수 " +
            "있습니다. 재야 장수는 연고 지역 근처 건물에서 목격될 확률이 높고, " +
            "탐색 명령에서는 그 확률이 더 오릅니다.\n\n" +
            "■ 정찰과 첩자\n" +
            "정탐 자동구독으로는 국경 인접 한 칸 도시의 대략적인 정보" +
            "(병력·치안·훈련·재해)만 알 수 있습니다. 적 장수 위치, 동맹 정보, " +
            "세력 전체 금/쌀 소유량은 첩자 미션으로만 얻을 수 있습니다. " +
            "자동 첩자 구독은 성과가 제한되어 가끔 기본 정보만 얻고, 적 도시를 " +
            "선택해 첩자 미션을 고르면 핀볼 미니게임이 열립니다. 지력이 높을수록 " +
            "공이 많고 점수 배수가 큽니다. 많이 딸수록 정보 단계가 오릅니다" +
            "(도시 정보→장수 위치→동맹→금/쌀 총량). 안전/베팅/올인 중 " +
            "위험도를 고를 수 있는데, 쓸데없이 올인하면 발각 확률이 크게 올라 " +
            "실행 장수가 포로가 될 수 있습니다. 얻은 정보는 일정 기간 유효하며 " +
            "[내정·병종]에서 확인할 수 있습니다. AI 세력도 첩자 활동을 해 " +
            "우리 정보가 샐 수 있습니다.\n\n" +
            "■ 상업 룰렛과 능력치 원칙\n" +
            "상업 발달은 확실한 도박이라 룰렛으로 결정됩니다. 자동상업 구독은 " +
            "상업수치를 담당 지력 비례 상한까지 유지하고, 직접 상업을 고르면 룰렛이 열립니다. " +
            "자금이나 장수 개인돈으로 베팅하고 올인도 할 수 있으며, 결과에 따라 " +
            "상업수치와 돈이 크게 오르내립니다. 지력이 높을수록 유리한 칸이 많고 " +
            "배당 배수가 크며, 지력 70 이상이면 다음 칸 미리보기, 90 이상이면 " +
            "한 번 더 돌릴 수 있습니다. 설계 원칙은 이렇습니다: 지력 쪽은 도박 " +
            "관련(탐색 슬롯, 첩자 핀볼, 상업 룰렛)으로 다 하고, 무력 쪽은 키보드 " +
            "컨트롤과 타이밍 관련(일기토, 후퇴전, 치안 방어)으로 다 합니다.\n\n" +
            "■ 훈련과 미니게임 패스 원칙\n" +
            "도시 패널의 훈련 자동은 담당 통솔 비례 상한(최대 90)까지만 올리고 경험치는 거의 오르지 않습니다. " +
            "훈련 직접을 고르면 부대 지휘 타이밍 미니게임이 열립니다. 흩어진 부대 8개와 충원 부대 2개를 " +
            "진형 신호에 맞춰 같은 표식의 자리와 빈틈에 배치하세요. 빨리 정확히 갖출수록 성과가 좋고 " +
            "퍼펙트급에서 통솔 경험치가 크게 쌓이며 훈련치는 상한 95까지 오릅니다. 훈련치는 전투력 배율에 " +
            "반영되고 매월 자연로그적으로 감쇠합니다. 훈련 직접 (야바위)는 대안으로, 엎어진 잔 세 개 중 " +
            "주사위가 든 잔을 섞인 뒤 맞히는 통솔 훈련입니다. 통솔이 높을수록 잔 이동을 쫓기 쉽고 " +
            "통솔 70/90 이상이면 잔 속을 한 번/두 번 엿볼 수 있으며, 베팅으로 돈을 벌 수도 있습니다(군주는 수도 금 가능).\n" +
            "미니게임은 처음엔 재미있어도 반복하면 질릴 수 있으므로 모든 미니게임(개간/치안/탐색 슬롯/" +
            "첩자 핀볼/상업 룰렛/훈련/야바위/일기토/후퇴전)에 패스(자동 처리) 선택지가 항상 있습니다. 시작 전에는 " +
            "자동 명령으로, 도중에는 자동 성과 수준으로 넘길 수 있어 불이익이 과하지 않습니다. 퍼펙트급 " +
            "경험치와 수동 상한은 직접 플레이의 보상으로만 남습니다.\n\n" +
            "■ 이동 중 이벤트\n" +
            "장수가 도시 사이를 이동할 때(재배치·방문·재야 장수 방랑) 경로와 인접 지역의 치안에 비례해 " +
            "이동 이벤트가 발생할 수 있습니다. 치안이 나쁜 곳일수록 도적이 상인행렬을 급습할 확률이 오릅니다. " +
            "도와주면 보물·개인돈·공적·상인 호의를 얻을 수 있지만 부상할 수 있고, 그냥 지나칠 수도 있습니다. " +
            "그 밖에 화타를 만나 치료·기력 회복·드물게 수명 보너스를 받거나, 보물을 발견하거나, 재야 인물을 " +
            "만나 친해지거나, 상인행렬에 투자해 이익을 볼 수 있습니다. AI·재야 장수는 수치로 자동 처리됩니다.\n\n" +
            "■ 주점 도박\n" +
            "슬롯에서는 은화 1, 금화 10, 금괴 100을 눌러 판돈을 쌓습니다. 룰렛에서는 먼저 번호나 홀짝을 고르거나 칩을 칸으로 끌어 놓으세요. 칩을 놓으면 개인돈에서 즉시 빠지고, 시작 전에 회수할 수 있습니다. 번호 적중은 원금 포함 12배, 홀짝은 2배입니다. 장수끼리 슬롯 대결을 하면 같은 판돈을 내고 승자가 모두 받습니다. 두 판마다 상대가 판돈을 올립니다. 혼자 기계에서 얻은 누적 순이익이 매입가 절반에 이르면 주모가 가게를 걸고 대결을 제안합니다. " +
            "세 릴의 금색 구간에서 모두 패링하면 잭팟입니다. 룰렛은 패링한 다음 감속을 누르는 시간으로 예상 정지점을 조절합니다. " +
            "혼자 기계를 이용하는 장수와 대결 상대도 각자의 개인금으로 판돈을 내고 배당을 받습니다. 반복하면 기력이 소모되고, " +
            "개인돈이 바닥나면 빚(최대 200, 충성도 -1)을 빌릴 수 있으며 딴 돈과 월급에서 상환됩니다. " +
            "패스/그만두기는 항상 가능합니다. 상대는 일반 손님이라, 크게 물리면 아내나 성인 딸을 담보로 걸고 오링나면 정실/측실 혼인관계로 맞이할 수 있어 무명 장수도 아내를 구할 수 있습니다. 지력 90 초과 손님은 판돈이 커지기 전에 떠나고, 내가 크게 지면 가족 담보 제안이 반대로 뜹니다. 일반 여성은 랜덤 얼굴과 랜덤 능력치(매력·지력·정치·가사)를 가지며, 처우 선택 화면에서 얼굴과 능력치를 보고 맘에 들면 정실/측실 혼인관계로, 아니면 자택 마당을 쓸거나 부엌에서 일하는 하녀(가사 담당)로 두거나 놓아줄 수 있습니다. 능력치가 높으면 자손 잇기 확률과 가문 수치에 소폭 반영되고, 가사가 좋은 하녀는 살림을 절약합니다. 출산은 매달 시도하는 것으로 봅니다. AI 장수는 매달 자동 판정하고(월간 임신 확률 정실 1.2%·측실 0.9%·하녀 0.7%, 보너스 포함 최대 2.0%), 플레이어는 장수 상세에서 [가문 자손 잇기]를 골라 그달 판정을 시작합니다(기력 2, 다음 달 재시도 가능). 배우자당 2명·장수당 총 3명까지만 태어나며(역사가 크게 달라지지 않도록 제한, 쌍둥이는 출산 시 약 1.5% 확률로 상한을 한 명 넘을 수 있음), 여성 가임 기간은 40세까지라 그 이후에는 임신 판정을 하지 않으며, 임신하면 9개월 뒤 화면 밖 가문 이벤트로 출산이 전해집니다. 같은 세력 안에 성인 딸이 있는 장수와는 친밀도 50부터 혼인을 제안할 수 있고, AI 세력은 세력 안에서 딸 혼인을 주선하기도 합니다. 하녀에게 자식이 생기면 측실로 승격되고, 생기지 않으면 하녀 NPC로 계속 남습니다. 자식 능력치는 항목마다 부모 중 한 명을 따라가는 유전으로 정해지며 소폭 변동이 붙고, 드물게 한 항목이 부모 둘보다 나은 재능이 발생합니다. 하녀 자식도 같은 재능 기회가 있습니다. 출산 문구와 장수 상세 가문 정보에 잠재력과 예상 능력치(통솔·무력·지력·정치·매력)가 표시되고, 남성·여성은 임신 시점에 정해지며, 16세가 되면 남성·여성 모두 신무장으로 성장해 아버지 세력에 합류합니다. 역사적 자식이 아니면 적당한 기본 이름이 제안되고, 유저 세력 자식은 출산 이벤트에서 기본 이름을 확정하거나 입력한 이름으로 바꿀 수 있습니다. 역사적 자식은 어머니가 해당 남편과 같은 세력에서 혼인관계일 때만 태어나고, 아니면 그 역사적 자식은 태어나지 않습니다. 다만 어머니가 다른 무장과 혼인관계여서 임신했다면 현재 남편과의 일반 자녀는 태어날 수 있습니다. 눈물 연출은 유명 여성 전용입니다.\n\n" +
            "■ 적국 첩자 조우와 판돈 대결\n" +
            "치안 등 내정을 수행하다 드물게 적국 첩자 장수와 조우할 수 있습니다. " +
            "첩자 임무를 막거나, 개인돈을 걸고 오링 날 때까지 슬롯식 판돈 대결을 하거나, 패스해 놓아줄 수 있습니다. " +
            "지력 90 초과 장수는 판돈이 커지기 전 잔액이 작으면 기본적으로 판을 떠나 손실을 끊고, " +
            "판돈이 커진 뒤에는 떠나는 데 위약금과 담보 정산 조건이 붙습니다. " +
            "개인돈이 부족하면 보유 보물을 담보로 걸고, 그래도 부족하면 가족(딸/아내) 담보 단계까지 진행합니다. " +
            "오링나면 진 쪽 장수는 포로가 되고 담보 보물은 승자에게 이전됩니다. " +
            "가족 담보는 인질/의탁/가문 관계 수치로만 처리되며, 후속 선택지는 석방·몸값·혼인 동맹·인질 유지 같은 비성적 처리만 있습니다. " +
            "부인이나 성인 딸은 정실/측실을 골라 혼인관계로 맞이할 수도 있습니다. 정실은 한 명만 가능하고, 교체하면 기존 정실은 측실로 내려가며 그 가문 관계가 나빠집니다. 혼인관계는 가문·세력 관계와 충성/원한으로 반영됩니다. 자식도 자연발생하지 않고 장수 상세에서 배우자/하녀 대상을 골라 [가문 자손 잇기]를 선택한 경우에만 확률 판정됩니다. " +
            "플레이어 장수가 져도 같은 규칙이 적용됩니다. " +
            "■ 감옥\n순찰에게 져서 백성 약탈에 실패하면 소지금이 전부 몰수되고, 소지금이 50에 못 미치면 감옥에 구속됩니다(자국·중립·평화 3개월, 적국 무기한). 포로 처우에서 구속을 고르면 감옥에 남겨 두고 도시 패널 [감옥]에서 찾아가 등용을 요청할 수 있으며, 수감이 오래될수록 원한이 내려가 등용이 쉬워집니다. 해방·몸값·보석금·처형(실제 사망)도 감옥에서 정합니다. 감옥 정원은 도시발전도에 따라 2~12명이며, 꽉 차면 수감할 수 없어 포로 처우는 처형 아니면 석방만 가능합니다. 석방돼 재야가 된 뒤 등용으로 얻으면 공적은 절반 인정이 아니라 0으로 초기화됩니다. 적국 장수를 처형하면 군주 신뢰도와 외교 신뢰도가 조금 떨어지고 처형 악명이 쌓입니다(유명 장수일수록 큼). 다만 악명 증가폭은 이미 악명이 높을수록 체감하고 불이익에는 소프트 캡이 있어 상한이 있으며, 악명은 비례 감쇠와 석방·몸값·포로 등용·외교 성공 같은 관용·화해 행위로 옅어져 무조건 석방만 하게 되지도, 칭왕 이상 확장 세력의 신뢰도가 디플레이션으로만 가지도 않습니다(전원 처형하면 여전히 무너집니다). 악명이 높으면 국가 신뢰도·외교 수락·등용·포로 회유가 어려워지고 적 장수가 항복 대신 도망·항전을 택해 포획이 줄며, 아군 충성도와 자국 민심도 떨어집니다. AI 군주는 매력이 클수록 처형 대신 감옥 수감·석방을 잘 고르고 오래 등용을 시도하며, 매력·신뢰도가 낮을수록 처형 쪽으로 기웁니다. AI 약탈은 신뢰도 낮을수록 자주 하지만 자국·관청 근처는 피하고 적국·중립 도시를 우선하며, 수감자가 많으면 그 달 약탈을 쉽니다. " +
            "배우자 획득 확률에 세력 크기 보너스는 없습니다. 대신 장수가 부족한 소국 장수는 신뢰도가 깎이더라도 중립지역 탐색 중 상인 약탈, 조세 행렬 약탈, 도시 백성 약탈 같은 행위를 자주 선택하고, 도시 전경에서는 소속 장수 전원이 갑옷·검을 찬 걷는 스프라이트로 농장·상업·관청·민가 업무장소를 오가고 상인·시민 남녀와 순찰병도 서로 다른 걷는 모습으로 구별되며(장수 초상화는 대사 말풍선에만 표시), 플레이어가 사는 도시는 ★내 자택이 금테로 보이고, 약탈 성향이 높은 장수가 백성과 마주치면 말풍선으로 약탈 기회와 백성의 도움 요청이 드러나며, 말풍선을 클릭하면 순찰 무장과의 실제 일기토를 관전해 그 결과로 정산하고 클릭하지 않으면 자동 정산 결과 말풍선만 뜹니다(플레이어 세력 장수는 클릭했을 때만 실행). 직급 낮고 돈 적은 무장은 녹봉이 적고 잃을 직급도 작아 상인단보다 가까운 민간인을 선호하며, 관청에서 떨어진 민간인과 동선이 겹치기 전 머리 위에 \"약탈할까..?\" 말풍선이 잠깐 떴다 사라집니다. 칭왕 이상 직급 경쟁구도 장수는 민간인을 지나칠 때 자제 말풍선을 띄우고 비켜 지나갑니다. 본인 자택 여자는 자택 안에서만 움직여 약탈 대상이 되지 않습니다. 도시 안에서는 관청에서 가까울수록 순찰병이 많아 관청 앞에서는 최대 100명까지 몰려오며 민간인이 도움을 청하면 순찰 무장과 일기토 화면으로 승부를 가리고 사병은 1/100만 참여합니다. 그 보상(금·쌀·사병 흡수)으로 버티며, 상인 가족이 동행한 경우(정해진 35%) 처우 결과로 아내/첩/성인 딸을 얻을 수 있습니다. 신뢰도는 일반적인 군주가 관직(군사·모사)을 줄 때 꺼리는 요소이지만 세력 평균 대비 상대 평가라, 소국 전반의 신뢰도가 다 낮으면 그 세력 안에서는 특정 장수만 단점을 받지 않습니다. 잘 버티면 자식이 16세에 성장한 장수가 되어 부족한 장수 풀을 조금씩 채웁니다. " +
            "적장을 포로로 잡거나 세력을 멸망시켰을 때도 그 가문의 부인/성인 딸을 정실/측실 혼인관계로 맞이하는 이벤트가 발생할 수 있습니다. 유부녀인 경우 원래 남편과 가문의 원한이 크게 남고 세력 관계가 크게 나빠지며, 석방·몸값·의탁 유지 같은 대안도 선택할 수 있습니다. 대교·소교·초선·두씨·변씨 등 유명 여성이 이런 식으로 혼인관계가 되면 초상화에 눈물이 흐르는 특별 연출과 대사가 한 번만 뜹니다. 배우자가 있는 장수가 전쟁이나 병 등 특정 사유로 사망하면 그 부인이 과부가 되어, 군주가 측실(또는 기존 규칙 안에서 정실)로 들이거나, 위로금을 주고 가문으로 돌려보내거나, 의탁을 유지하거나, 같은 세력 다른 장수에게 혼인 제안할 수 있습니다. 같은 세력이므로 석방은 없습니다. 과부가 여성 무장 본인이면 장수로서 계속 활동하고 남편 사망으로 혼인관계만 풀린 상태라 군주의 측실로 들일 수 있습니다. 여성 무장 배우자는 장수 능력치에 매력 70·지력 65·정치 65·가사 60 하한이 보장되어 랜덤 일반 여성 하녀보다 하한이 높고, 자손 잇기 확률과 자식 잠재력도 유리합니다. 과부·하녀·측실 혼인 제안 후보는 능력 좋은 부하가 우선 추천되며 종합 능력이 표시됩니다.\n\n" +
            "■ 장수 기력과 병\n" +
            "건강한 장수는 매월 기력이 100까지 회복됩니다. 일반 임무에 50을 쓰며 술 한 잔으로 50, 무희 공연으로 100을 회복합니다. 소유한 주점에서는 둘 다 무료입니다. 전투도 별도로 기력을 소모합니다. 기력이 바닥난 상태에서 무리하면 " +
            "가벼운 병, 심한 병, 영구 능력치 하락으로 이어질 수 있고, 심한 병 상태에서 " +
            "패전하면 사망할 수도 있습니다. 자동화 구독으로 장수를 쉬게 하세요.\n\n" +
            "■ 신무장 등록\n상단 [신무장] 메뉴에서 이름·성별·탄생년도·능력치(통솔·무력·지력·정치·매력)·배치 세력을 설정해 신무장을 등록할 수 있습니다. 남성/여성 모두 가능하고, 배치 세력을 재야로 두거나 15세 미만이면 재야 장수로 등록되어 성년이 되면 등용할 수 있습니다.\n\n■ 등용\n" +
            "상단 [등용]에서 재야 장수를 자금으로 등용할 수 있습니다. " +
            "군주의 매력이 높을수록, 장수 능력이 낮을수록 성공 확률이 높습니다. " +
            "실패해도 비용은 나갑니다.\n\n" +
            "■ 외교와 군사/모사\n" +
            "상단 [외교]에서 지력 높은 장수를 군사(1명)/모사(최대 3명)로 등록하면 " +
            "자동구독 상한·정탐/첩자 성과·외교 성공률·상황 관리 제안이 좋아져 군주가 편해집니다. " +
            "적을 많이 만들지 말고 하나의 전쟁만 하세요. 동시 전쟁이 2개 이상이면 다면전 압박으로 민심이 흔들립니다. " +
            "외교 성공률은 사신 능력뿐 아니라 관계·선물 호의 누적·공통의 적·상대 다면전·불가침 신뢰 같은 상황 요인으로 결정되며, " +
            "상황 관리를 잘하면 제안 가능 관계 문턱도 낮아집니다. 동맹/불가침(12개월)/강화를 제안할 수 있고, " +
            "불가침을 파기해 공격하면 신뢰를 크게 잃습니다. 장수마다 신뢰도가 있어 이반·동맹 배신·포로 귀순·담보 강탈을 반복하면 떨어지고 여포처럼 역사적 배신자는 처음부터 낮습니다. 군주 신뢰도는 국가 신뢰도가 되어 외교 수락, 상인과 민심, 점령 시 약탈 경향에 영향을 줍니다. 약속을 지키고 시간이 지나면 회복됩니다. 군사의 제안을 따르면 전선을 줄이고 국경을 안정시킬 수 있습니다. " +
            "군사가 전투 출정·병·포로 등으로 부재중이면 모사 중 공적이 가장 높은 사람이 능력치가 아니라 공적순으로 대행합니다. " +
            "능력치 높은 사람을 쓰기 위해 공적만 있고 능력치 낮은 모사를 방출하면 FA 시장으로 풀리며, 방출된 장수는 원한 세력에는 " +
            "가지 않거나 불리하고 적대 세력에는 유리하게 영입됩니다. FA 목록과 영입 가능 여부는 [등용] 화면에서 확인합니다.\n\n" +
            "■ 저장\n" +
            "상단 [저장]/[불러오기]에서 슬롯 3개에 저장할 수 있습니다.\n\n" +
            "■ 조작\n" +
            "지도: 드래그로 이동, 마우스 휠 또는 두 손가락 핀치로 줌, 도시를 눌러 정보 확인.\n" +
            "ESC 또는 안드로이드 뒤로가기: 열린 패널 닫기, 게임 중이면 타이틀로 돌아가기.\n" +
            "설정에서 볼륨, 언어(한국어/English), 해상도(PC)를 바꿀 수 있습니다.";

        private const string EnglishText =
            "■ Goal\n" +
            "Capture at least 80% of the 120 cities to win. Capture them all for " +
            "complete unification. You lose if your faction is destroyed or another " +
            "faction takes 80%.\n\n" +
            "■ Getting Started\n" +
            "Start a new game, pick a scenario (190/200/208/220) and a faction, " +
            "then choose how to start: as the ruler, as one of that faction's officers, " +
            "or as a new officer you create (name, gender, birth year, stats) placed in that faction. " +
            "In officer mode your officer is marked with ★ in the top bar, and runs city commands " +
            "and mini-games in the city they are in. Their loyalty stays at 100 so they never defect; " +
            "if they die, you continue in ruler mode. " +
            "Small factions are harder but can grow by absorbing neutral cities.\n\n" +
            "■ Turns\n" +
            "One turn is one month. Press [End Turn] when you are done: AI factions " +
            "act, then city income minus troop upkeep is paid and troops recover " +
            "a little.\n\n" +
            "■ Moving and Attacking\n" +
            "Select one of your cities on the map to see connected cities. " +
            "[Move] to your own city, [Attack] an enemy city; allied cities cannot " +
            "be attacked. Two thirds of the city's troops march, led by its best " +
            "officer. Leadership, might, intelligence and troop numbers decide the " +
            "battle, and defenders get a wall bonus. Win to capture the city.\n\n" +
            "■ Domestic Affairs\n" +
            "Each city can issue each command once per turn. A full stamina bar covers two missions  " +
            "(Develop/Conscript/Search/Pacify/Cultivate/Commerce). Higher development means more " +
            "income and a higher troop cap; higher morale means more income. " +
            "Capturing and conscription lower morale. Gold is spent on commands, " +
            "recruiting and diplomatic gifts. Large armies cost more upkeep, so " +
            "keep income in balance.\n\n" +
            "■ Officers\n" +
            "Tap an officer in the city panel to see age and loyalty, reward them " +
            "to raise loyalty, or move them to another of your cities. Very low " +
            "loyalty makes officers leave. Officers die of old age, and a successor " +
            "takes over when a ruler dies. Capturing a city may take defending " +
            "officers prisoner; try to recruit them or release them.\n\n" +
            "■ Maintenance and Units\n" +
            "In [Upkeep & Units] you can toggle scouting/security/waterworks/training/" +
            "auto-cultivation/auto-search/auto-spy/auto-commerce subscriptions. With auto-cultivation on, cultivation is " +
            "maintained up to a politics-scaled auto cap every month with no mini-game, " +
            "protecting rice income. Choosing manual cultivation opens a farm " +
            "mini-game (till, sow, weed, water); doing well raises cultivation up " +
            "to 95 with a harvest bonus. Fertile land needs less tilling, while " +
            "neglected land with low cultivation is overgrown with weeds. Turning " +
            "the subscription off lets cultivation fall monthly and cuts income. " +
            "Subscriptions cost gold monthly in proportion to cities, development " +
            "and troops. Auto caps scale with the assigned officer stats (politics/intelligence 100 gives cultivation/commerce cap 100; low stats mean a low cap). Assign an officer in the city panel, or the best officer per item is chosen automatically. Security below 30 invites bandits, and disasters cut income " +
            "until waterworks repair them. Your unit investment ratios (infantry/archers/" +
            "repeaters/cavalry/heavy cavalry/catapults/rams) become the army composition; " +
            "advanced units cost an upkeep premium and downgrade to infantry if unpaid. " +
            "Attacking across a river or sea starts a naval battle on deck: only archers " +
            "shoot until a boarding bridge connects, a higher warship share puts more " +
            "archers on high ground, and cavalry is nearly useless aboard ship.\n\n" +
            "■ Manual Battle and Duels\n" +
            "When attacking you can choose auto battle or manual command. In manual " +
            "command you order squads to hold formation or charge, and a duel lets you " +
            "Higher leadership means reinforcements arrive and formation changes complete faster, with a shorter vulnerable window. " +
            "control the officer directly. There is no separate parry button: press " +
            "Hand against a hand attack and Foot against a foot attack just before it " +
            "lands to parry and counter. The wrong kind whiffs and you take the hit, " +
            "so watch the wind-up. There is no grab button: move in close while the foe " +
            "is not attacking to auto-grab them, then direction + attack to throw them. " +
            "Moving in while the foe is swinging or kicking gets you hit instead of " +
            "grabbing. Entering the foe frontal range makes them switch to an attack " +
            "stance, so walking straight in to grab almost never works. Close in after " +
            "an attack ends, while they are staggered or eating, or circle to their " +
            "side or back (for example by jumping over). The held officer can mash " +
            "attack to break free. The thrown officer crashes " +
            "into soldier squads for collision damage and takes fall damage. A bigger " +
            "might advantage raises the grab success rate.\n\n" +
            "■ Security Tower Defense, Merit and Promotion\n" +
            "Choosing manual security in the city panel opens a tower defense. " +
            "Map size follows city importance and terrain shapes such as rivers " +
            "and mountains are reflected. Place soldier posts, arrow towers and " +
            "watchtowers (adjacent range/fire bonus) to stop bandits on the road " +
            "to the gate. Taking no damage raises security far more (auto cap " +
            "50, manual up to 95) and results accumulate as merit. Even with low " +
            "might grants more placement points and firepower; with low " +
            "stats, spend personal gold on placement points and upgrades. " +
            "Personal gold comes from salary, rewards and harvest bonuses; merit " +
            "promotes officers through ranks with command bonuses and higher pay. " +
            "Farm mini-game results also add merit.\n\n" +
            "■ Market, Tavern, Grades and Experience\n" +
            "Open the market from the city panel to buy famous weapons, horses " +
            "and treasures with an officer personal gold. Weapons appear in " +
            "duels with a stat bonus, and a famous horse guarantees retreat " +
            "in a retreat battle. In the market you can also gift luxury " +
            "items to another officer of yours to raise affinity and loyalty, " +
            "or recruit private troops with personal gold. Private troops " +
            "are elites with HP 2, so they take two clean hits to kill, " +
            "and they replace regular soldiers up to their number inside " +
            "the basic formation total (the total does not grow, and " +
            "surplus private troops stay out of the battle). In manual " +
            "battle they appear as gold-crested elite soldiers. They also " +
            "help city security. Free officers can also gather private " +
            "troops and, once they have enough, raise a banner at an " +
            "empty city to found their own faction. Empty cities hold " +
            "only defense-only Later Han magnate/regional militia; " +
            "they never attack, but you must win the battle to take " +
            "the city. And " +
            "security-defense placement, and cost monthly personal-gold " +
            "upkeep (some desert if unpaid); the cap scales with rank and " +
            "leadership. In the tavern you only meet officers who " +
            "are actually in the city: other factions officers only while " +
            "really visiting for scouting or luxury shopping, free officers " +
            "only near their home region. Talk or buy drinks to raise " +
            "affinity and attempt recruitment. Tap the hostess to order a drink. Holding a banquet raises same-faction officers' affinity and " +
            "loyalty by scale (small/medium/large), plus city morale and " +
            "host merit, at higher cost with a 3-month cooldown. Affinity " +
            "feeds recruitment chance and marriage proposals; loyalty feeds " +
            "defection checks. AI officers also spend personal gold on " +
            "private troops and banquets. At affinity 100+ with an officer who has an adult daughter, you may propose marriage to her as primary/secondary spouse, so new and ordinary officers can also gain a wife. The proposal succeeds by chance (bonus from excess affinity, charm, family bond and same faction); refusal lowers affinity and starts a 6-month cooldown. You may also propose your own household servant or concubine in marriage to a same-faction officer as primary/secondary spouse (choose servant/concubine and target in the officer detail; primary spouse excluded). If accepted she becomes that officer's spouse (a concubine keeps her children record) and the two officers become in-laws, raising affinity and loyalty and making defection harder. Acceptance depends on the servant's/concubine's charm/housekeeping, the officers' affinity and whether the target already has a spouse; refusal slightly lowers affinity and starts a 6-month cooldown. As ruler, you may also force a same-faction officer's wife (primary/secondary) to divorce and take her as your concubine (officer detail). The officer's loyalty will plummet from humiliation and he will likely defect to a hostile faction; family bond and reputation fall and other officers' loyalty dips. Manual mini-game results are " +
            "graded Normal/Great/Perfect; only Perfect gives large experience " +
            "that raises the related stat (cultivation=politics, " +
            "security=leadership+might, search/spy/commerce=intelligence). Auto handling gives almost no experience. " +
            "Search also has an auto-search subscription that keeps free-officer " +
            "sighting odds numeric only; manual search opens a slot machine. " +
            "Matching symbols win personal gold and draw a crowd, and a bigger " +
            "crowd raises the chance of meeting a free officer among them. " +
            "Spend personal gold on bigger bets or extra plays. Free officers " +
            "are likelier to be sighted near their home region, and search " +
            "raises that chance further.\n\n" +
            "■ Scouting and Spies\n" +
            "The scouting subscription only reveals approximate intel on " +
            "cities adjacent to your border (troops, security, training, " +
            "disaster damage). Enemy officer locations, alliances and a " +
            "faction total gold/rice require spy missions. Auto-spy is " +
            "limited to occasional basic intel; selecting an enemy city " +
            "and choosing a spy mission opens a pinball mini-game. Higher " +
            "intelligence means more balls and a bigger score multiplier. " +
            "Scoring more raises the intel level (city, officer locations, " +
            "alliances, gold/rice totals). Choose Safe, Bet or All-in: " +
            "reckless all-in play sharply raises detection risk and the " +
            "officer may be captured. Intel stays valid for a while and " +
            "can be checked in [Upkeep & Units]. AI factions also spy, " +
            "so your intel can leak.\n\n" +
            "■ Commerce Roulette and Stat Principles\n" +
            "Commerce is outright gambling, decided by roulette. Auto-commerce " +
            "keeps commerce up to the cap of 65; manual commerce opens the " +
            "roulette. Bet faction gold or the officer personal gold, all-in " +
            "included; commerce and gold swing hard with the result. Higher " +
            "intelligence means more favorable pockets and bigger payouts; " +
            "INT 70+ previews the next pocket and INT 90+ grants an extra spin. " +
            "Design principle: intelligence is all about gambling (search slot, " +
            "spy pinball, commerce roulette), while might is all about keyboard " +
            "control and timing (duels, retreat battles, security defense).\n\n" +
            "■ Training and the Mini-game Pass Principle\n" +
            "Auto training in the city panel only raises training to a leadership-based cap (max 90) with almost no EXP. " +
            "Manual training opens a squad-command timing game: on the formation signal, place 8 scattered squads and 2 reinforcement squads into their matching slots and gaps. Faster and more accurate is better; Perfect grants large Leadership EXP and training can reach 95. Training scales combat power and decays logarithmically each month. Train (shell game) is an alternative: track which of three overturned cups hides the die after shuffling. Higher Leadership makes cups easier to track, Leadership 70/90+ grants one/two peeks, and an optional personal-gold bet can pay out.\n" +
            "Mini-games can get tiresome when repeated, so every mini-game (cultivation, security, search slot, spy pinball, commerce roulette, training, shell game, duels and retreat battles) always offers Pass (auto). Before starting it becomes the auto command; mid-game it resolves at auto-level performance without excessive penalty. Perfect-grade EXP and manual caps remain rewards for playing.\n\n" +
            "■ Travel Events\n" +
            "When officers travel between cities (relocation, visits, free-officer wandering), events may occur based on route and neighboring security. Poor security raises bandit raids on merchant caravans: help for treasure, personal gold, merit and merchant goodwill at injury risk, or pass by. You may also meet Hua Tuo for treatment, stamina and rare longevity, find treasure, befriend a free officer, or invest with a caravan. AI and free officers resolve numerically.\n\n" +
            "■ Tavern Gambling\n" +
            "In the tavern, slot and roulette gambling can earn personal gold. Choose a bet and play repeatedly; higher intelligence improves matching symbols, favorable roulette pockets and payouts. A growing crowd may draw a free officer. Repeated play drains stamina, and if gold runs out you may borrow debt (max 200, loyalty -1), repaid from winnings and salary. Pass/Quit is always available. Your opponent is a common guest: badly hooked, he pledges his wife or adult daughter, and if he goes bust you may take her into marriage as primary/secondary spouse, so even an obscure officer can gain a wife this way. A guest with INT over 90 leaves before the stakes grow, and if you lose heavily the family-pledge offer comes to you instead. Common women have a randomly generated face and random stats (charm, intelligence, politics, housekeeping); on the decision screen you see her face and stats and may take her into marriage as primary/secondary spouse if she pleases you, keep her as a household servant sweeping the yard or working in the kitchen, or let her go. High stats slightly help the family-line chance and household numbers, and a skilled servant saves household expenses. Children never occur naturally: in the officer detail, choose a spouse/servant from the list and select [Continue the Family Line] to start it, costing 10 stamina with a 3-month cooldown; the result arrives 9 months later as an off-screen household event. If a servant has a child she is raised to secondary spouse, otherwise she remains a servant NPC. A child's stats inherit each stat from one parent or the other with slight variation, and rarely one stat is a talent surpassing both parents; a servant's child has the same talent chance. The birth message and the officer detail family summary show potential and expected stats (Leadership, Might, Intelligence, Politics, Charm), the child's sex is determined at pregnancy, and at age 16 the child, male or female, grows into a new officer joining the father's faction. A non-historical child gets a suitable suggested name, and for a player-faction child the birth event lets you confirm the suggestion or enter your own name. A historical child is born only when the mother is married to that husband within the same faction; otherwise that historical child is not born. If she is married to another officer and becomes pregnant, a non-historical child with her current husband can still be born. The tear scene is only for famous women.\n\n" +
            "■ Enemy Spy Encounters and Stake Duels\n" +
            "During security and other domestic work, you may rarely encounter an enemy spy officer. " +
            "Block the mission, stake personal gold in a slot-style duel until one side is broke, or pass and let them go. " +
            "Officers with INT over 90 normally leave before the pot grows while their balance is small; after the pot grows, leaving requires an exit fee and collateral settlement. " +
            "If personal gold runs short, treasures are pledged first, then family (daughter/wife) collateral. " +
            "Going broke makes the loser a prisoner and transfers pledged treasures to the winner. " +
            "Family collateral is handled only as hostage/dependence/family-bond values, with non-sexual follow-ups: release, ransom, marriage alliance, or keeping them as hostage/dependents. " +
            "A wife or adult daughter can also be taken into marriage as a primary or secondary spouse. Only one primary spouse is allowed; replacing her demotes the former primary and worsens that family bond. Marriage affects family/faction relations and loyalty/grudge. Children never occur naturally; they are rolled only when you choose a spouse/servant target in the officer detail and select [Continue the Family Line]. " +
            "The same rules apply when your officer loses. " +
            "Capturing an enemy officer or destroying a faction can also trigger an event to take that household's wife or adult daughter into marriage as a primary or secondary spouse. Taking a married woman leaves a deep grudge with her husband and family and greatly worsens faction relations; release, ransom, or keeping them as dependents are alternatives. When a famous woman such as Da Qiao, Xiao Qiao, Diao Chan, Lady Du or Lady Bian enters marriage this way, a one-time scene with tears over her portrait and a line of dialogue is shown. When an officer with a wife dies in war, of illness, or from another cause, his wife becomes a widow: the ruler may take her as a secondary spouse (or primary under the usual rules), send her back to her family with condolence gold, keep her as a dependent, or propose her in marriage to another officer of the same faction. There is no release option within the same faction. If the widow is herself a female officer, she keeps serving as an officer and only her marriage tie is dissolved, so the ruler may take her as a concubine. A female-officer spouse uses her officer stats with guaranteed floors (Charm 70, INT 65, Politics 65, Housekeeping 60), higher than a random common servant, and gives better family-line chance and child potential. Marriage-proposal candidates for widows, servants and concubines prioritize able subordinates, with their ability score shown.\n\n" +
            "■ Officer Stamina and Illness\n" +
            "Commands and battles drain officer stamina. Overworking at zero stamina can " +
            "cause light illness, severe illness and permanent stat loss, and losing a " +
            "battle while severely ill can be fatal. Use subscriptions to rest officers.\n\n" +
            "■ Register New Officer\n" +
            "Use the [New Officer] menu to register an officer with a name, gender, birth year, stats (Leadership, Might, Intelligence, Politics, Charm) and faction placement. Male or female; free placement or under 15 registers as a free officer recruitable when grown.\n\n" +
            "■ Recruiting\n" +
            "Use [Recruit] to hire free officers with gold. A charming ruler and a " +
            "less famous officer raise the success chance. The cost is paid even " +
            "on failure.\n\n" +
            "■ Diplomacy and Strategist/Advisors\n" +
            "In [Diplomacy], register a brilliant strategist (1) and advisors (up to 3) " +
            "to raise auto caps, scout/spy results, diplomacy chances, and advice quality. " +
            "Do not make many enemies; fight one war at a time. Two or more simultaneous wars " +
            "strain morale. Diplomacy chances depend on situation factors (relations, gift goodwill, " +
            "common enemies, their multi-front wars, non-aggression trust) as well as the envoy, " +
            "and good situation management lowers the relations threshold. Propose alliances, " +
            "non-aggression (12 months), or peace; breaking non-aggression costs trust. " +
            "If the strategist is away in battle, ill, or captured, the advisor with the highest merit acts in their place, by merit rather than ability. " +
            "Expelling a high-merit but low-ability advisor releases them to the free-agent market; they refuse or disfavor their grudge faction " +
            "and sign favorably with its enemies. See the FA list and availability in [Recruit].\n\n" +
            "■ Saving\n" +
            "Save and load in three slots from the top menu.\n\n" +
            "■ Controls\n" +
            "Map: drag to pan, mouse wheel or two-finger pinch to zoom, tap a city " +
            "for details.\n" +
            "ESC or Android Back: close the open panel, or return to the title " +
            "during a game.\n" +
            "Settings let you change volume, language (한국어/English) and " +
            "resolution (PC).";
    }
}
