"""A short tour of the house, rope, ability, enemy and menu sounds in one file, for listening. Not committed output."""
import soundfile as sf, numpy as np, os
R = 44100; D = "Client/Assets/Gorge/Sound/Resources/GorgeSound/"
TOUR = ["Things/door_open_0", "Things/door_shut_0", "Things/latch_0", "Things/chest_open_0", "Things/pour_0", "Things/hoe_0", "Things/sow_0", "Things/pick_0",
        "Things/hammer_0", "Things/phone_ring_0", "Things/handset_0", "Things/big_bell_0", "Things/cable_brake_0", "Rim/whistle", "Rim/echo", "Rim/cloth",
        "Abilities/hook_throw_0", "Abilities/hook_catch_0", "Abilities/brush_0", "Abilities/echo_show_0", "Abilities/beat_good_0", "Abilities/beat_miss_0",
        "Abilities/stage_lever_0", "Abilities/paper_face_on_0", "Fight/foe_call_0", "Fight/foe_call_1", "Fight/foe_hit_0", "Fight/foe_steal_0", "Fight/taken_back_0",
        "Ui/press_0", "Ui/no_0", "Ui/coin_0", "Ui/done_0", "Ui/page_0"]
parts = [np.concatenate([sf.read(D + n + ".wav")[0], np.zeros(int(.6 * R))]) for n in TOUR]
os.makedirs("Art/Sound/demo", exist_ok=True); sf.write("Art/Sound/demo/things-demo.wav", np.concatenate(parts).astype(np.float32), R, subtype="PCM_16"); print(round(sum(map(len, parts)) / R, 1), "s")
