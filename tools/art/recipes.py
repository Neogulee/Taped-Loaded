"""그림 목록. 이름은 게임 안 id(적은 EnemyDefinition.Id)와 같아야 ArtLibrary가 찾는다.

크기 기준(플레이테스트 6차부터): 1유닛 = 32px. 게임은 그림을 늘이거나 줄이지 않고 이 밀도 그대로 그린다
(CombatRenderer.WorldPixelsPerUnit). 그래서 모든 그림의 도트 크기가 같다. 예전에는 그림마다 1유닛에 16~32px로 달라
굵은 도트와 가는 도트가 한 화면에 섞였다. 뽑는 크기는 "몸 지름 × 1.25 × 32px"이고, 투명 여백을 자르면
칠해진 부분이 대개 판정 지름과 비슷해진다.
"""

# 대상 설명(prompt)에는 무엇을 그릴지만 쓴다. 화풍은 스타일이, 색은 팔레트가 정한다.
# 6차: 주인공을 망가풍 치비로 바꾸면서 적도 같은 화풍(rd_pro__default, "cute ... in anime manga style")으로 다시 뽑았다.
# 7차("더 일본 덕후스럽게"): 주인공을 쥐귀 메카닉 소녀로 바꾸고, 적을 모에풍(반짝이는 큰 눈, 볼터치)으로 다시 뽑았다.
# 먼지 뭉치는 후보 둘 다 해골처럼 보여 6차 그림을 두었다. 보스 셋은 12-18에 7차 설명으로 다시 뽑았다(초록 바탕).
# "fang"처럼 날카로운 낱말을 넣으면 검열(content_rejected)에 걸렸다. 흰 바탕을 대고 remove_bg를 켠다.
ASSETS = [
    # id, 설명(사람용), 크기, 대상 설명
    # "tinkerer"·"tool belt"를 넣으면 옆에 작업대를 같이 그렸다.
    # 24px(다듬으면 22px)는 픽셀이 적다고 해서 32px로 다시 뽑았다. 그때 22px 그림을 --reference로 줘서 같은 생쥐로 그리게 했다.
    # 6차: "못생겼다, 망가 스타일로 귀엽게"라서 2등신 치비로 다시 뽑았다(rd_pro__default). 회청색 털은 어두운 바닥에 묻혀서 크림색으로.
    # 넣은 그림은 손에 든 스패너를 지우고(왼쪽 반을 거울로 옮김) 초록 입을 갈색으로 칠한 것이다.
    # 7차: 크림금발 쥐귀 소녀(RD Pro) → "카와이이한 일본 소녀로, 저런 피부색 말고" → 검은 양갈래 소녀(RD Lite) →
    # "못생겼어. 라비리비 등장인물처럼 귀엽귀엽게"라서 분홍 양갈래·흰 살결·큰 분홍 눈의 소녀로 다시 뽑았다.
    # 32px로는 얼굴이 안 살아 48px 캔버스로 뽑고(다듬으면 36px, 게임에서 1.1칸), 팔레트를 걸지 않는다(no_palette).
    # 특정 게임·캐릭터 이름은 넣지 않았고(검열·저작권), 쥐귀로 우리 캐릭터를 지킨다. 바탕은 흰 옷과 안 섞이게 초록.
    # 걷기: 이 그림의 48px 원본(out/retrodiffusion/player_9.png)을 input_image로 rd_advanced_animation__walking,
    # frames_duration 8, return_spritesheet(4×2 시트) → playerwalk-1~8. 서 있는 그림과 같은 상자(5,5,42,42)로 자른다.
    # 숨쉬기(rd_advanced_animation__idle)는 눈을 감아 버려 안 넣었다.
    ("player", "주인공(땜장이 소녀)", 48,
     "super cute chibi anime girl mechanic in a cheerful 2D platformer game style, very round big head, huge glossy "
     "pink eyes with big white sparkle highlights, very pale milky white skin, rosy blush, small open happy smile, fluffy "
     "bright pastel pink hair in two bouncy twin tails with a little ahoge, small round mouse ears on her head, white and "
     "pink frilly dress with a little orange tool apron, goggles resting on her hair, short legs and round little boots, "
     "happy pose, the whole body visible from head to feet with a small margin, front view, on a plain bright green "
     "background"),
    ("mini_cleaner", "미니 청소봇", 26,
     "small cute round robot vacuum cleaner enemy in kawaii anime style, pastel blue-grey plastic shell, a small face "
     "screen with big shiny grumpy eyes and pink blush marks, two little ear-shaped bumps on top, tiny spinning side "
     "brushes, front three-quarter view, full body, on a plain white background"),
    # 20px로 뽑으면 14px밖에 안 돼서(판정 지름 16px보다 작다) "filling the whole frame"을 넣어 26px로 다시 뽑았다(다듬으면 20px).
    # 바탕 지우기가 흰 바탕을 못 지워서 generate.remove_white로 지웠다.
    ("drone", "드론", 26,
     "small kawaii green quadcopter drone enemy in moe anime style filling the whole frame, four little propellers, one "
     "huge round sparkling eye with star highlights and long eyelashes, pink blush, hovering, front view, full body, "
     "on a plain white background"),
    ("security_bot", "경비 로봇", 36,
     "kawaii boxy orange security robot enemy in moe anime style, a visor screen showing big sparkling determined anime "
     "eyes, pink blush marks, a little police cap, stubby little legs, holding a small toy-like blaster pistol, front "
     "view, full body, on a plain white background"),
    ("ball_bot", "쇠공 로봇", 44,
     "cute purple-grey steel ball robot enemy in kawaii anime style, curled up into a round armored ball, one big "
     "sparkling cyan anime eye with a star highlight peeking out, pink blush mark, riveted metal plates, front view, "
     "full body, on a plain white background"),
    ("dust_bunny", "먼지 뭉치", 24,
     "cute fluffy grey-beige dust bunny enemy in anime manga style, a round ball of dust and lint with stray fluffy wisps, "
     "tiny angry black eyes, front view, full body"),
    # 새 적 넷(R-43~45). 지금 들어 있는 그림은 tools/art/placeholders.py가 코드로 그린 임시판이다(돈이 안 든다).
    # AI로 바꿀 때는 아래 설명으로 뽑아 --pick한다. 서빙 로봇의 쟁반은 보는 쪽(오른쪽)에 세워 들어야 방패로 읽힌다.
    ("toaster", "토스터(부서지면 식빵 둘)", 34,
     "cute angry red toaster robot enemy in anime manga style, two slices of bread poking out of the top slots, "
     "chrome lever on the side, big angry eyes on the front, tiny stubby feet, front view, full body"),
    ("toast", "식빵(토스터 조각)", 20,
     "cute angry slice of toast bread enemy in anime manga style filling the whole frame, golden brown crust, "
     "tiny angry black eyes, front view, full body"),
    ("serving_bot", "서빙 로봇(쟁반 방패)", 40,
     "cute silver restaurant serving robot enemy in anime manga style, round dome head with a glowing cyan visor, "
     "holding a big round metal tray upright on its right side like a shield, small wheels, front view, full body"),
    ("sprinkler", "스프링클러(숨었다 솟음)", 30,
     "cute angry pop-up lawn sprinkler robot enemy in anime manga style rising out of a hole in the floor, blue "
     "nozzle head with angry eyes, metal riser pipe, water droplets spraying out, front view, full body"),
    # 둘째 묶음(R-46~48). 이것도 지금은 placeholders.py의 임시판이다.
    ("microwave", "전자레인지(코앞에서 터짐)", 32,
     "cute angry cream-colored microwave oven robot enemy in anime manga style, glowing orange light behind the dark "
     "door window with angry eyes inside, control panel with buttons on the right, tiny feet, front view, full body"),
    ("wireless_charger", "무선 충전기(둘레를 고침)", 32,
     "cute round flat wireless charging pad robot enemy in anime manga style, dark navy disc with a glowing green ring "
     "and a green lightning bolt in the middle, small eyes, short cable tail, front three-quarter view, full body"),
    ("iron", "다리미(뜨거운 자국)", 34,
     "cute angry red clothes iron robot enemy in anime manga style, silver soleplate pointing right, black handle on "
     "top, puffs of white steam, angry eyes on its side, side view, full body"),
    ("washer", "세탁기(나선 탄)", 48,
     "cute angry white front-loading washing machine robot enemy in anime manga style, round glass door with swirling "
     "blue water and angry eyes inside, control panel with a dial on top, short feet, front view, full body"),
    # 104px로 뽑으면 개를 작게(45px) 그리고 흰 판 위에 얹었다. "filling the whole frame"을 넣자 꽉 차게 그렸다.
    # 바탕 지우기가 흰 판을 못 지워서 generate.remove_white로 지웠다.
    ("robot_dog", "보스: 로봇 경비견", 104,
     "a big orange robot guard dog boss in kawaii moe anime style filling the whole frame, chibi proportions with a big "
     "round head, floppy metal ears, huge sparkling angry anime eyes with star highlights, pink blush marks, a cute "
     "pouting mouth, metal armor plates, a spiked collar with a bell, standing on four legs, front three-quarter view, "
     "full body, large and centered, on a plain bright green background"),
    ("robot_vacuum", "보스: 로봇청소기", 96,
     "a huge round robot vacuum cleaner boss in kawaii moe anime style filling the whole frame, shiny silver and pastel "
     "blue body, a big face screen with huge sparkling angry anime eyes with star highlights, pink blush marks, a cute "
     "pouting mouth, little cat-ear shaped sensors on top, red warning lights, two spinning side brushes, front "
     "three-quarter view, full body, large and centered, on a plain bright green background"),
    ("printer_3d", "보스: 3D 프린터", 100,
     "a big boxy 3D printer machine boss in kawaii moe anime style filling the whole frame, pastel purple frame with a "
     "nozzle print head on top, a front display screen showing huge sparkling angry anime eyes with star highlights, "
     "pink blush marks, a cute pouting mouth, little spool of pink filament on the side like a hair bun, stubby little "
     "feet, front view, full body, large and centered, on a plain bright green background"),
    ("gun", "총(색은 게임이 총마다 곱한다)", 16,
     "small scrap pistol made of junk wrapped in tape, light grey and white, side view, pointing right"),
    # 바닥 얼룩. 게임은 그림의 색은 버리고 모양(흰 실루엣)만 검게 아주 옅게(알파 0.1) 드문드문 깐다(CombatRenderer.ScatterDecals).
    # 처음에는 제 색 그대로 넓이 1유닛²당 0.07개를 깔았더니 얼룩이 적처럼, 나사가 잡동사니처럼 보여 화면이 지저분했다(6차).
    # 그래서 "흩어진 나사"(decal-2)는 지웠다. 주울 것과 헷갈리는 바닥 장식은 넣지 않는다. 스타일은 rd_tile__tile_object.
    # 기름 얼룩은 바탕 지우기가 남긴 흰 테두리와 밝은 점을 지웠다.
    ("decal-1", "바닥 얼룩(모양만 쓴다)", 32,
     "a dark oil stain puddle on the floor, irregular splat shape, seen from directly above"),
]

# 이어 붙이는 타일. 밝은 회색으로 뽑고 방마다 색을 곱한다. 한 장이 2유닛(64px)이다.
# rd_tile__single_tile은 팔레트를 주면 2~3색만 썼다. 곱하는 색이 명암을 맡으니 오히려 깔끔하다.
TILES = [
    ("floor", "바닥 타일", 64,
     "light grey square ceramic kitchen floor tiles with thin grout lines, subtle scuffs and tiny chips, flat even "
     "lighting, seen from directly above"),
    ("wall", "벽 타일(방 벽 색을 곱한다)", 64, "light grey painted brick wall texture with a few cracks, flat even lighting"),
]

# 한 장에 물건 여러 개를 그리는 시트. 잘라서 <id>-1, <id>-2 …로 넣고, 게임은 주울 것마다 하나를 고른다.
# 잘린 물건은 한 변이 칸 크기(px)인 정사각형 가운데에 둔다. 모두 같은 칸이라 화면에서 픽셀 크기가 같다.
# 12px "나사 더미" 한 장은 무엇인지 안 읽혔다(플레이테스트 4차). 한눈에 아는 물건 하나씩이 작아도 읽힌다.
SHEETS = [
    # id, 설명(사람용), 시트 크기, 칸 크기, 대상 설명
    ("junk", "잡동사니(줍는 것) 여러 가지", 256, 16,
     "small scrap junk pickups dropped by broken household robots: a steel hex nut, a silver screw, "
     "a brass gear cog, a coiled copper spring, a AA battery with a copper top, a green circuit chip, "
     "a roll of grey duct tape, a bent nail, a metal washer, a red bottle cap. "
     "Each item small and simple with a bold dark outline"),
]

# 부품 카드 아이콘(남은 것 5의 ⑨). id는 "part-" + PartDefinition.Id. 카드 왼쪽 위에 2배로 그린다(ImGuiDraw.PartIcon).
# 2026-12: rd_lite__simple 32px, 부품마다 1장($0.05). 대상 설명은 모두 끝에 ICON_SUFFIX가 붙는다.
# 이 환경의 셸은 결과 주소(S3)에 못 닿아서, Retro Diffusion MCP의 fix_pixel_art(neural, 32×32, $0.005)에 주소를 넘겨
# PNG를 base64로 돌려받았다. 이때 바탕이 흰색으로 채워져 와서 generate.remove_white와 팔레트 맞추기로 다듬었다.
# 처음 뽑은 타이어 조각은 검은 덩어리, 아이스팩은 흰 바탕에 묻히는 흰 주머니라서 설명을 바꿔 다시 뽑았다(seed 11).
ICON_SUFFIX = ", single object icon, centered, bold dark outline, on a plain white background"

PART_ICONS = [
    # 부품 id, 이름(사람용), 대상 설명(ICON_SUFFIX 앞)
    ("toothpick", "이쑤시개", "a small bundle of wooden toothpicks tied together"),
    ("sewing_needle", "바늘", "a long silver sewing needle with red thread looped through its eye, diagonal"),
    ("fridge_magnet", "냉장고 자석", "a red horseshoe fridge magnet with silver tips"),
    ("compass", "나침반", "a round brass pocket compass with a red needle and a glass face"),
    ("straw", "빨대", "a red and white striped bendy drinking straw, diagonal"),
    ("cross_pipe", "+자 배관", "a grey metal plus-shaped cross pipe fitting with four open round ends"),
    ("shower_head", "샤워기 헤드", "a round chrome shower head with a short neck, many small water holes on its face"),
    ("fork", "포크", "a silver kitchen fork with three prongs, diagonal"),
    ("rubber_band", "고무줄", "a small bundle of orange rubber bands looped together"),
    ("ping_pong_ball", "탁구공", "a bright orange ping pong ball with a small shine highlight"),
    ("tire_scrap", "고무 타이어 조각", "a curved strip cut from a dark grey rubber bicycle tire, showing clear zigzag tread on its surface"),
    ("ice_pack", "아이스팩", "a medium blue gel cold pack pouch with white frost speckles and a darker blue border"),
    ("frozen_peas", "냉동 완두콩", "a green plastic bag of frozen peas covered in frost"),
    ("pc_fan", "컴퓨터 쿨러", "a square black computer cooling fan with grey curved blades and screw holes in the corners"),
    ("battery", "건전지", "a rectangular 9-volt battery, black and gold with two snap terminals on top"),
    ("copper_wire", "구리선", "a coil of shiny copper wire with two stripped ends sticking out"),
    ("power_strip", "멀티탭", "an orange power strip extension block with three sockets and a short coiled black cable with a plug"),
    ("spring", "스프링", "a big shiny silver steel coil spring, upright"),
    ("oil_can", "윤활유", "a small green metal oil can with a long thin spout and a drop of oil, side view"),
    ("rubber_grip", "고무 손잡이", "a black rubber handlebar grip with raised ridges, diagonal"),
    ("bike_rack", "자전거 짐받이", "a black metal bicycle rear luggage rack with parallel rails, side view"),
    ("rubber_gasket", "고무 패킹", "a thick black rubber o-ring gasket seal, a round ring"),
    ("firecracker", "폭죽", "a red paper firecracker stick with a lit sparkling fuse"),
    ("balloon", "풍선", "a shiny red party balloon with a curly string"),
    ("butane_can", "부탄가스", "a portable blue and silver butane gas canister with a red warning label, upright"),
    ("lighter", "라이터", "a red plastic disposable lighter with a small yellow flame on top"),
    ("chili_flakes", "고춧가루", "a small glass shaker jar full of red chili pepper flakes with a metal cap"),
    ("charcoal", "숯 덩어리", "a black charcoal briquette lump with glowing orange embers and cracks"),
    ("pressure_weight", "압력솥 추", "the round black weighted pressure valve cap from a pressure cooker with a puff of white steam coming out"),
    ("thermostat", "온도 조절기", "a round beige boiler thermostat with a big dial, temperature marks and a red needle"),
    ("glue", "접착제", "a yellow squeeze tube of super glue with a red pointed cap and a glue drop"),
    ("chewing_gum", "껌", "a sticky wad of bright pink chewing gum stretched with a string of gum"),
    ("magnifier", "돋보기", "a magnifying glass with a round glass lens with a shine and a brown wooden handle, diagonal"),
    ("hex_nut", "육각 너트", "a heavy thick bronze hex nut seen at an angle"),
    ("razor_blade", "면도날", "a thin double-edged steel razor blade with a slotted center"),
    ("glasses", "안경", "a pair of round brown tortoiseshell reading glasses, front view"),
    ("dice", "주사위", "a red six-sided die cube with white pips hanging from a small metal keyring"),
    ("wind_up_key", "태엽 장치", "a brass wind-up key with a butterfly shaped handle and a short shaft"),
    ("plunger", "뚫어뻥", "a toilet plunger with a red rubber cup and a wooden handle, upright"),
    ("hair_dryer", "헤어드라이어", "a pink handheld hair dryer, side view, nozzle pointing right"),
    ("power_drill", "전동 드릴", "a yellow and black cordless power drill with a silver drill bit, side view, pointing right"),
    ("car_battery", "자동차 배터리", "a black car battery box with a red positive terminal and a black negative terminal on top"),
    ("fire_extinguisher", "소화기", "a red fire extinguisher with a black hose and a silver handle, upright"),
    ("blender_blade", "믹서기 칼날", "a silver four-pronged blender blade assembly with sharp angled blades on a dark hub, top view"),
    ("gas_torch", "가스 토치", "a handheld kitchen butane blow torch with a red body, black nozzle and a blue flame shooting right"),
    # 시너지 부품 14종(R-51~64, 2026-12-04). 같은 방식으로 뽑았다. 팝콘은 컵에 담은 그림(seed 7·11)이 복잡해서 알갱이 셋(seed 13)으로, 양말은 seed 11.
    ("super_ball", "탱탱볼", "a small bouncy rubber super ball, bright magenta with swirling yellow stripes and a shine"),
    ("spray_bottle", "분무기", "a plastic spray bottle with a blue trigger nozzle head and light blue liquid inside"),
    ("barbell_plate", "역기 원판", "a heavy black iron barbell weight plate with a center hole and a raised rim, seen at a slight angle"),
    ("matchbox", "성냥갑", "a small open red matchbox with a few red-tipped wooden matches sticking out"),
    ("popcorn", "팝콘 알갱이", "three big puffy yellow popcorn kernels with orange shading, simple flat shapes"),
    ("steam_valve", "증기 밸브", "a brass steam valve with a red round handwheel on top of a short metal pipe"),
    ("ice_pick", "얼음 송곳", "an ice pick with a long sharp steel spike and a red wooden handle, diagonal"),
    ("bellows", "풀무", "a wooden fireplace bellows with brown leather pleats and a brass nozzle, side view"),
    ("odd_socks", "짝짝이 양말", "a pair of mismatched socks, one red striped sock and one blue sock, crossed over each other"),
    ("funnel", "깔때기", "an orange plastic kitchen funnel with a wide cone top and a narrow spout"),
    ("cooking_oil", "식용유", "a clear plastic bottle of golden yellow cooking oil with a green cap and a green label"),
    ("highlighter", "형광펜", "a neon green highlighter marker pen with its cap off showing the chisel tip, diagonal"),
    ("dry_ice", "드라이아이스", "a chunk of pale blue dry ice block with wisps of cold vapor curling off it"),
    ("bowling_ball", "볼링공", "a glossy dark purple bowling ball with three finger holes and a white shine highlight"),
    # 몸을 지키는 부품(R-72~75). 지금은 tools/art/placeholders.py가 그린 임시 아이콘이다. 이 설명으로 뽑아 --pick하면 덮어쓴다.
    ("wood_plank", "나무 판자", "a thick brown wooden plank board with wood grain and two nails, diagonal"),
    ("cork_coaster", "코르크 받침", "a round tan cork trivet coaster with a speckled cork texture"),
    ("vitamin_bottle", "비타민 통", "a small orange vitamin pill bottle with a white cap and a white label"),
    ("trash_lid", "쓰레기통 뚜껑", "a round galvanized steel trash can lid with a handle on top, held like a shield"),
    ("frying_pan", "프라이팬", "a black cast iron frying pan with a short handle, diagonal"),
    ("hard_hat", "공사장 안전모", "a yellow construction hard hat with a front brim, side view"),
    ("band_aids", "반창고 묶음", "two crossed beige adhesive bandages with pink centre pads"),
    ("dropper", "스포이트", "a glass eyedropper pipette with a red rubber bulb and a green drop at the tip, diagonal"),
    ("barbed_wire", "가시 철사", "a small coil of grey barbed wire with sharp twisted barbs"),
]

# 제공자별 설정. 값은 generate.py로 먼저 본다(--yes 없으면 청구 없음).
RETRO_DIFFUSION = {
    "endpoint": "https://api.retrodiffusion.ai/v2/inferences",
    "edit_endpoint": "https://api.retrodiffusion.ai/v2/edit",
    # rd_pro: 장당 $0.18, 12~256px. 싸게 볼 때는 rd_lite__topdown(장당 $0.05).
    # rd_pro__simple이 색 6~20개의 깔끔한 덩어리를 그렸다. rd_pro__topdown은 여백을 많이 남겨서 프린터에만 썼다.
    # 6차부터 캐릭터는 rd_pro__default(주인공과 같은 화풍). 예전 적·보스는 rd_pro__simple·rd_pro__topdown이었다.
    "style": "rd_pro__default",
    "styles": {"decal-1": "rd_tile__tile_object"},
    "no_palette": ("player",),
    "tile_style": "rd_tile__single_tile",
    # 256×256만 되고 장당 $0.18. 물건마다 크기가 제각각으로 나온다.
    "sheet_style": "rd_pro__inventory_items",
    # 부품 아이콘(PART_ICONS). 장당 $0.05, 32px에서도 덩어리가 또렷했다.
    "icon_style": "rd_lite__simple",
}

PIXELLAB = {
    "endpoint": "https://api.pixellab.ai/v2/create-image-pixen",
    "view": "high top-down",
    "outline": "single color black outline",
    "detail": "low detail",
}

# 모든 그림이 같은 색을 쓰게 하는 팔레트(ENDESGA 32). 시험판은 그림마다 색이 34~67개씩 섞였다.
PALETTE = [
    "be4a2f", "d77643", "ead4aa", "e4a672", "b86f50", "733e39", "3e2731", "a22633",
    "e43b44", "f77622", "feae34", "fee761", "63c74d", "3e8948", "265c42", "193c3e",
    "124e89", "0099db", "2ce8f5", "ffffff", "c0cbdc", "8b9bb4", "5a6988", "3a4466",
    "262b44", "181425", "ff0044", "68386c", "b55088", "f6757a", "e8b796", "c28569",
]

SEED = 7
