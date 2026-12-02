"""그림 목록. 이름은 게임 안 id(적은 EnemyDefinition.Id)와 같아야 ArtLibrary가 찾는다.

크기 기준(플레이테스트 6차부터): 1유닛 = 32px. 게임은 그림을 늘이거나 줄이지 않고 이 밀도 그대로 그린다
(CombatRenderer.WorldPixelsPerUnit). 그래서 모든 그림의 도트 크기가 같다. 예전에는 그림마다 1유닛에 16~32px로 달라
굵은 도트와 가는 도트가 한 화면에 섞였다. 뽑는 크기는 "몸 지름 × 1.25 × 32px"이고, 투명 여백을 자르면
칠해진 부분이 대개 판정 지름과 비슷해진다.
"""

# 대상 설명(prompt)에는 무엇을 그릴지만 쓴다. 화풍은 스타일이, 색은 팔레트가 정한다.
# 6차: 주인공을 망가풍 치비로 바꾸면서 적도 같은 화풍(rd_pro__default, "cute ... in anime manga style")으로 다시 뽑았다.
ASSETS = [
    # id, 설명(사람용), 크기, 대상 설명
    # "tinkerer"·"tool belt"를 넣으면 옆에 작업대를 같이 그렸다.
    # 24px(다듬으면 22px)는 픽셀이 적다고 해서 32px로 다시 뽑았다. 그때 22px 그림을 --reference로 줘서 같은 생쥐로 그리게 했다.
    # 6차: "못생겼다, 망가 스타일로 귀엽게"라서 2등신 치비로 다시 뽑았다(rd_pro__default). 회청색 털은 어두운 바닥에 묻혀서 크림색으로.
    # 넣은 그림은 손에 든 스패너를 지우고(왼쪽 반을 거울로 옮김) 초록 입을 갈색으로 칠한 것이다.
    ("player", "주인공(생쥐 땜장이)", 32,
     "cute chibi mouse mechanic in anime manga style, oversized round head, huge shiny black eyes with white sparkle "
     "highlights, small pink blush cheeks, big round pink ears, cream white fur, welding goggles pushed up on the forehead, "
     "short orange work apron, tiny body and small feet, cheerful smile, standing alone, full body, front view"),
    ("mini_cleaner", "미니 청소봇", 26,
     "small cute round robot vacuum cleaner enemy in anime manga style, blue-grey plastic shell, one big glowing red eye "
     "with an angry little frown, tiny spinning side brushes, front three-quarter view, full body"),
    # 20px로 뽑으면 14px밖에 안 돼서(판정 지름 16px보다 작다) "filling the whole frame"을 넣어 26px로 다시 뽑았다(다듬으면 20px).
    # 바탕 지우기가 흰 바탕을 못 지워서 generate.remove_white로 지웠다.
    ("drone", "드론", 26,
     "small cute green quadcopter drone enemy in anime manga style filling the whole frame, four little propellers, one "
     "big round black camera eye with a white highlight, hovering, front view, full body"),
    ("security_bot", "경비 로봇", 36,
     "cute boxy orange-brown security robot enemy in anime manga style, big glowing visor eye, stubby little legs, "
     "holding a small blaster pistol, front view, full body"),
    ("ball_bot", "쇠공 로봇", 44,
     "cute purple-grey steel ball robot enemy in anime manga style, curled up into a round armored ball, one big glowing "
     "cyan eye peeking out, riveted metal plates, front view, full body"),
    ("dust_bunny", "먼지 뭉치", 24,
     "cute fluffy grey-beige dust bunny enemy in anime manga style, a round ball of dust and lint with stray fluffy wisps, "
     "tiny angry black eyes, front view, full body"),
    # 104px로 뽑으면 개를 작게(45px) 그리고 흰 판 위에 얹었다. "filling the whole frame"을 넣자 꽉 차게 그렸다.
    # 바탕 지우기가 흰 판을 못 지워서 generate.remove_white로 지웠다.
    ("robot_dog", "보스: 로봇 경비견", 104,
     "a big orange robot guard dog boss in cute anime manga style filling the whole frame, chibi proportions with a big "
     "head, metal armor plates, glowing red eyes, spiked collar, standing on four legs, front three-quarter view, full "
     "body, large and centered"),
    ("robot_vacuum", "보스: 로봇청소기", 96,
     "huge round robot vacuum cleaner boss in cute anime manga style, silver metal body, a big angry cartoon face with "
     "glowing red eyes on the front, red warning lights, two spinning side brushes, front three-quarter view, full body, "
     "centered"),
    ("printer_3d", "보스: 3D 프린터", 100,
     "big purple 3D printer machine boss in cute anime manga style, boxy frame with a nozzle print head, a glowing red eye "
     "light and an angry cartoon expression on its front panel, front view, full body, centered"),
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
