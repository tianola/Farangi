# Where every object stands. Ids are the ones the game picks up or listens to.
U=lambda a,b:r.uniform(a,b)
P=place
# stove corner
P('barrel_stove',S[0],S[1],.03,20,id='stove'); P('wooden_axe',-1.42,3.02,.30,30,1,(-14,8)); P('wicker_basket_01',-1.32,2.52,.0,15); P('bark_debris_01',-1.32,2.5,.07,40,.42); P('vintage_electric_kettle',S[0]-.12,S[1]-.11,TOPZ+.003,205,.72,id='kettle')
# dresser at the back, filled
DY=2.66; P('painted_wooden_cabinet_02',-.35,DY,0,2,(.96,.86,.93))
for z,row in((1.62,(('tea_set_01',['tea_set_01_plate_large_circular_03'],-.3,80),('tea_set_01',['tea_set_01_plate_large_square_01'],-.05,80),('tea_set_01',['tea_set_01_plate_large_circular_03'],.22,80))),(1.98,(('tea_set_01',['tea_set_01_teapot_01'],-.24,0),('tea_set_01',['tea_set_01_cup_small_02'],.03,0),('tea_set_01',['tea_set_01_cup_small_01'],.2,0)))):
    for n,p,x,t in row: P(n,-.35+x,DY-.02+(.12 if t else -.02),None if not t else z-.18,r.uniform(-20,20) if not t else 0,.95,(t,0),p,top=z)
P('ceramic_pot',-.52,DY-.08,None,10,.5,top=1.45); P('modified_thermos',-.12,DY-.12,None,40,.95,top=1.45); P('wine_bottles_01',.02,DY-.02,None,30,1,parts=['wine_bottles_01_bordeaux'],top=1.45)
P('wicker_basket_02',-.55,DY,None,0,1.0,parts=['wicker_basket_02_base','wicker_basket_02_lid'],top=2.62) if False else None
# right wall: the white cabinet with the radio, pictures and cards over it
CX=2.09; P('painted_wooden_cabinet',CX,2.02,0,-90,(1.,1.,.88)); P('vintage_radio_transceiver',CX+.02,2.16,None,-83,1.25,top=1.5,id='radio'); P('book_encyclopedia_set_01',CX+.08,1.52,None,-90,.8,parts=['book_encyclopedia_set_01_book%02d'%i for i in range(1,8)],top=1.5); P('brass_candleholders',CX-.04,2.52,None,-60,.85,parts=['brass_candleholder_01'],top=1.5,id='candle')
P('hanging_picture_frame_02',X1-.004,2.05,1.78,-90,.82); P('mantel',0,0) if False else None
for i,(y,z) in enumerate(((1.28,1.62),(1.36,1.80),(1.16,1.74),(1.22,1.49),(2.62,1.70),(2.58,1.55))): P('postcard_set_01',X1-.012,y,z,-90,.8,(0,U(-7,7)),['postcard_%02d'%(1+i*3)])
P('Ukulele_01',2.27,.98,.62,-90,1.15,(-9,0)); P('wooden_broom',2.30,.52,.13,-96,1.,(-6,0)); P('rubber_boots',2.14,.80,.0,-70,1.,parts=['rubber_boots_dirty_l','rubber_boots_dirt_r']); P('fishermans_hat',2.33,1.24,1.98,-90,1.,(-78,0))
# rocking chair, rug, stool, suitcase
P('Rockingchair_01',1.28,2.28,-.10,-28,.98,id='chair'); P('wooden_stool_01',.62,1.72,0,20,.95); P('modified_thermos',.62,1.72,None,70,.9,top=.8); P('vintage_suitcase',1.92,2.86,0,-14,1.,parts=['vintage_suitcase_01_bottom','vintage_suitcase_01_clasp','vintage_suitcase_01_handle','vintage_suitcase_01_top']); P('vintage_suitcase',1.92,2.80,.57,-18,.86,(90,0),['vintage_suitcase_02_bottom','vintage_suitcase_02_clasp','vintage_suitcase_02_handle','vintage_suitcase_02_top'])
s=Set(); s.grid(lambda u,v:(-.45+1.75*u+.02*math.sin(v*9),1.15+1.05*v,.012+.010*noise.noise(V((u*5,v*4,2)))+.03*max(0,math.sin(u*3+1.8)-.96)*8),50,30,'fabric_pattern_07#dull',(1.75/.7,1.05/.7)); done(s,'rug')
# the counter: everything the coffee needs, left to right as you stand behind it
C=.93; P('brass_pot_02',-.55,.62,C,8,.86,id='tray'); P('metal_jug',.42,.60,C,30,.78,id='water'); P('can_rusted',.08,.52,C,60,.78,id='coffee'); P('tea_set_01',.22,.74,C,-30,.95,parts=['tea_set_01_sugar_cup_01'],id='sugar')
P('wooden_cutting_board',-1.28,.62,C,4,1.05); P('tea_set_01',-1.18,.60,None,160,.62,parts=['tea_set_01_cup_small_01'],top=1.1,id='cup'); 
for i,(x,y) in enumerate(((-1.42,.52),(-1.40,.72))): P('tea_set_01',x,y,None,U(0,360),.62,parts=['tea_set_01_cup_small_02'],top=1.1)
P('tea_set_01',-1.72,.50,C,0,.66,parts=['tea_set_01_saucer_circular_03']); P('tea_set_01',-1.72,.50,C+.012,40,.66,parts=['tea_set_01_saucer_circular_04']); P('tea_set_01',-1.72,.50,C+.024,70,.66,parts=['tea_set_01_saucer_circular_03'])
P('Lantern_01',-2.08,.56,C,30,1.05,id='lantern'); P('croissant',.70,.52,C+.02,30,.9); P('croissant',.74,.62,C+.02,75,.9); P('wooden_bowl_01',.72,.70,C,0,.85); P('lemon',.68,.70,C+.075,20,.95,(80,0)); P('lemon',.77,.73,C+.075,120,.9,(70,0)); P('food_pears_asian_01',.73,.64,C+.055,40,1.2); P('vintage_binocular',-1.74,.76,C+.02,150,.95,id='binoculars')
# under the counter
for x,n,t in((-1.75,'wooden_crate_01',4),(-.95,'metal_jerrycan',92)): P(n,x,.74 if n!='wooden_crate_01' else .66,.0,t,.8)
# shelf over the hatch, hooks, shelves on the left wall
for x,p in((-1.7,'russian_food_cans_01_can_cond'),(-1.58,'russian_food_cans_01_can_fish'),(-1.44,'russian_food_cans_01_salt_box')): P('russian_food_cans_01',x,.45,2.33,U(-30,30),1.9,parts=[p])
for x,p in((-.95,'wine_bottles_01_champagne'),(-.82,'wine_bottles_01_alsace')): pass
P('brass_pot_01',-.25,.45,2.33,0,.62) if False else None
P('can_rusted',-.6,.45,2.33,40,.9); P('wooden_bowl_01',-.28,.45,2.33,0,.75); P('pot_enamel_01',.12,.45,2.33,20,.8,parts=['pot_enamel_01_base','pot_enamel_01_lid']) if False else P('metal_jug',.18,.45,2.33,20,.62)
for x,k in((-1.72,.78),(-1.46,.62)): P('brass_pan_01',x,.62,1.60 if k>.7 else 1.67,180,k,(-88,0),id='pan' if k>.7 else '')
P('wooden_spoon',-.12,.62,1.855,0,.9,(-90,90)) ; P('yellow_onion',.36,.60,1.86,0,.9); P('yellow_onion',.33,.63,1.79,90,.95); P('yellow_onion',.385,.62,1.73,190,.9); P('yellow_onion',.35,.60,1.66,20,.85)
for z,L in((1.48,(('wine_bottles_01',.88,['wine_bottles_01_champagne'],.86),('wine_bottles_01',.98,['wine_bottles_01_alsace'],.84),('russian_food_cans_01',1.12,['russian_food_cans_01_can_cond'],1.9),('russian_food_cans_01',1.21,['russian_food_cans_01_can_cond'],1.9),('can_rusted',1.36,None,.85),('russian_food_cans_01',1.51,['russian_food_cans_01_salt_box'],1.9))),(1.83,(('brass_pot_01',.94,None,.62),('metal_jug',1.18,None,.68),('tea_set_01',1.36,['tea_set_01_cup_small_02'],.7),('tea_set_01',1.47,['tea_set_01_cup_small_01'],.7),('tea_set_01',1.57,['tea_set_01_cup_small_02'],.7))),(2.16,(('wicker_basket_01',1.05,None,.62),('pot_enamel_01',1.42,['pot_enamel_01_base','pot_enamel_01_lid'],.85)))):
    for n,y,p,k in L: P(n,X0+.125,y,z,U(-40,40) if n not in('wicker_basket_01',) else 90,k,parts=p)
P('hanging_industrial_lamp',.25,1.75,CEIL-.03,0,.40,id='lamp'); P('wooden_ladder',.9,2.92,.0,8,1.) if False else None
P('power_box_01',1.12,-.045,2.45,0,.55,parts=['power_box_01_box','power_box_01_door']) if False else None
P('modular_electric_cables',1.0,.335,1.35,180,1.2,parts=['cable_lightswitch'],id='switch')
# the front wall and terrace
P('vintage_telephone_wall_clock',1.09,-.012,1.36,0,1.0,id='phone'); P('industrial_wall_lamp',2.52,-.02,2.02,0,.8,id='walllamp'); P('street_lamp_02',4.15,-.03,1.72,0,.82,id='streetlamp')
P('painted_wooden_bench',3.38,-.36,0,2,1.0); P('small_lpg_tank',.55,-.28,0,20,.85); P('small_lpg_tank',.18,-.30,0,170,.85); P('wooden_barrels_01',-2.75,-.46,0,10,.82,parts=['wooden_barrels_01_barrel01']); P('potted_plant_01',-2.72,-.5,None,40,.72,parts=['potted_plant_01_stem','potted_plant_01_pebbles','potted_plant_01_pot','potted_plant_01_leaves'],top=1.2,middle=False)
P('wooden_crate_02',-3.62,-.42,0,92,.85,parts=['wooden_crate_02_crate','wooden_crate_02_lid']); P('metal_toolbox',-3.45,-.45,None,-20,1.,parts=['metal_toolbox','metal_toolbox_tray','metal_toolbox_lid','metal_toolbox_handle','metal_toolbox_handle_latch_l','metal_toolbox_handle_latch_r'],top=.8); P('fishermans_hat',-3.86,-.42,None,60,1.,top=.8)
P('standing_chalkboard_01',2.72,-1.05,0,-24,.78,id='board'); P('wooden_table_02',1.77,-2.05,0,-5,(.78,.86,.93)); P('chess_set',1.62,-2.04,None,12,.62,top=.9,id='chess') ; P('tea_set_01',2.02,-1.98,None,60,.62,parts=['tea_set_01_cup_small_02'],top=.9); P('wooden_stool_01',1.05,-1.95,0,70,.95); P('folding_wooden_stool',2.62,-2.05,0,95,.95)
P('watering_can_metal_01',4.15,-.95,0,-50,1.05); P('wooden_bucket_01',-2.15,-.42,0,20,.85,parts=['wooden_bucket_01','wooden_bucket_01_handle'],id='bucket') ; P('dry_branches_medium_01',-4.35,-.62,.02,86,.7); P('old_tyre',4.28,-2.25,.31,80,.95) if False else P('planter_pot_clay',4.18,-2.42,0,0,1.25); P('periwinkle_plant',4.18,-2.42,.22,0,1.1,parts=['periwinkle_plant_01_LOD0'])
# boxes and pots with plants along the railing
for x,k in((-1.95,1.),(2.05,1.),(3.78,.92)): 
    P('planter_box_01',x,-TD-.16,.60,180,(1.0*k,.62,.62))
    for i in range(5): j=r.randrange(4); P(*(('fern_02',x-.36*k+i*.18*k,-TD-.17,.83,U(0,360),U(.34,.5))),parts=['fern_02_'+'abcd'[j]]) if (i+int(x*7))%2 else P('nettle_plant',x-.36*k+i*.18*k,-TD-.17,.82,U(0,360),U(1.3,1.9),parts=[('nettle_plant_tall_a_LOD0','nettle_plant_tall_b_LOD0','nettle_plant_medium_a_LOD0')[j%3]])
    for i in range(3): P('periwinkle_plant',x-.3*k+i*.3*k,-TD-.20,.82,U(0,360),U(.7,.95),parts=['periwinkle_plant_0%d_LOD0'%(1+(i*2+j)%6)])
for x,y in((4.05,-.35),(-4.45,-.3),(2.46,-.28)): P('planter_pot_clay',x,y,0,U(0,360),U(.85,1.15)); P('fern_02',x,y,.18,U(0,360),U(.45,.6),parts=['fern_02_'+'abcd'[r.randrange(4)]])
for i in range(26): # weeds that found a crack
    x=U(T0,T1); 
    if -2.05<x<2.4: continue
    P('weed_plant_02',x,U(-.12,-.05),.0,U(0,360),U(.5,1.),parts=['weed_plant_02_%s_LOD0'%'abcde'[r.randrange(5)]])
# the basket
P('wicker_basket_01',G,-TD-.42,.75,0,1.15,id='basket')
# scanned rock around the house: the room is cut into it
for n,x,y,z,t,k in(('rock_face_01',-5.9,1.7,-.9,0,1.),('rock_face_02',-5.6,.9,2.2,10,1.1),('rock_face_01',5.9,1.6,1.2,185,1.),('rock_face_02',5.3,.9,-1.7,190,1.2),('namaqualand_cliff_02',-1.,2.6,-7.6,0,.62),('rock_face_01',-3.4,1.9,-3.3,10,.9),('rock_face_01',2.0,1.9,-3.4,178,.95),('mountainside',12.5,3.2,-6.5,4,.8),('mountainside',-13.5,2.6,-5.,-4,.75)): P(n,x,y,z,t,k)
