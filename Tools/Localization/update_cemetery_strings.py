"""Cemetery, second-key objectives and crypt journal in both supported languages."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]/'Assets/_Game/Data'
STRINGS={
'map_cemetery':('OLD CEMETERY','בית הקברות הישן'),
'crypt_death':('The buried dead claimed you.','שלדי מנהרת הקבורה הרגו אותך.'),
'move_grave':('E — slide the central grave stone aside','E — הזזת האבן של הקבר המרכזי הצידה'),
'grave_opening':('The ledger is moving. Stairs descend beneath the grave.','האבן זזה. מתחת לקבר נחשפות מדרגות.'),
'grave_opened':('The burial vault has been opened','הכניסה למנהרת הקבורה פתוחה'),
'take_crypt_key':('E — take the ossuary key from the neck chain','E — לקיחת מפתח הקבורה מהשרשרת'),
'crypt_key_taken':('Ossuary key recovered','מפתח הקבורה נאסף'),
'crypt_key_acquired':('Second gate key recovered. Return to the cabin and turn the OSSUARY / II lock beside the fuse panel. Both keys and power are required.','המפתח השני לשער נאסף. חזור לבקתה וסובב את מנעול הקבורה השני ליד לוח הנתיך. נדרשים שני המפתחות וחשמל.'),
'crypt_key_missing':('Second key missing. Search beneath the cemetery central grave.','המפתח השני חסר. חפש מתחת לקבר המרכזי בבית הקברות.'),
'turn_crypt_key':('E — turn the ossuary key in lock II','E — סיבוב מפתח הקבורה במנעול השני'),
'crypt_lock_unlocked':('Ossuary lock II released','מנעול הקבורה השני שוחרר'),
'first_lock_opened':('One lock released. The other key lock must also be turned.','מנעול אחד שוחרר. יש לסובב גם את המנעול השני.'),
'crypt_boss_awake':('The armoured warden is summoning the buried. Break its bones.','השומר המשוריין מזמן שלדים. שבור את עצמותיו.'),
'crypt_boss_down':('The warden has fallen. Its summoned dead collapse. Recover the key from its neck.','השומר הובס והשלדים מתפרקים. קח את המפתח שעל צווארו.'),
'objective_crypt_key':('Recover the second key beneath the cemetery.','אסוף את המפתח השני מתחת לבית הקברות.'),
'objective_gate_unlock':('Turn both key locks beside the cabin fuse panel.','סובב את שני מנעולי המפתח ליד לוח הנתיך בבקתה.'),
'inventory_crypt_key':('Ossuary key II: {0}','מפתח הקבורה השני: {0}'),
'gate_locked':('The powered gate is secured by two key locks in the cabin.','לשער יש חשמל, אך הוא נעול בשני מנעולי מפתח בבקתה.'),
'gate_key_acquired':('Research key recovered. The cemetery warden carries the other key. Both cabin locks and the fuse are required.','מפתח המחקר נאסף. השומר שמתחת לבית הקברות נושא את המפתח השני. נדרשים שני המנעולים והנתיך.'),
'power_restored':('Circuit powered. Both cabin key locks must also be released.','החשמל פועל. יש לשחרר גם את שני מנעולי המפתח בבקתה.'),
'circuit_alive':('Power restored. Recover the research and cemetery keys, then turn both locks beside this panel.','החשמל חזר. אסוף את מפתחות המחקר והקבורה וסובב את שני המנעולים שליד הלוח.'),
'hint_crypt_key':('The old cemetery stands beside the trail between the cabins. Slide its central grave ledger with E. The stairs lead to branching tunnels. Ordinary skeletons break after two axe strikes or one shot. The armoured warden takes eight hits with either weapon. Its death destroys the other skeletons and releases the neck key.','בית הקברות הישן נמצא לצד השביל שבין הבקתות. הזז ב־E את האבן של הקבר המרכזי ורד במדרגות. השלדים הרגילים נשברים משתי מכות גרזן או ירייה אחת. השומר המשוריין דורש שמונה פגיעות מכל נשק. מותו מחסל את יתר השלדים ומאפשר לקחת את המפתח שעל צווארו.'),
'hint_gate_unlock':('Install the fuse and turn both separate locks in the starting cabin: the research key and the ossuary key. Then follow the restored lights to the north gate.','התקן את הנתיך וסובב את שני המנעולים הנפרדים בבקתה הראשונה: מפתח המחקר ומפתח הקבורה. לאחר מכן עקוב אחר האורות אל השער הצפוני.'),
'checkpoint_crypt_open':('Central grave opened','הקבר המרכזי נפתח'),
'checkpoint_crypt_boss':('Ossuary warden defeated','שומר מנהרת הקבורה הובס'),
'checkpoint_crypt_key':('Ossuary key recovered','מפתח הקבורה נאסף'),
'checkpoint_crypt_lock':('Second cabin gate lock released','המנעול השני בבקתה שוחרר'),
'note_crypt_title':('THE WARD FAMILY VAULT','מנהרת הקבורה של משפחת וורד'),
'note_crypt':('BLACKPINE BURIAL GROUND / 1849\n\nThe central ledger slides sideways. Beneath it are stairs and old burial passages, with several junctions and blind branches. Bring the hand light, spare batteries and a weapon. No lamp burns below.\n\nOrdinary skeletons break after two axe blows or a single shotgun hit. The armoured warden in the far hall calls more bones from the floor. Eight axe blows or firearm hits bring it down. Its fall also breaks the remaining skeletons. The second gate key hangs around its neck.\n\nThe north gate needs the fuse circuit and TWO keys. Turn the research key and the ossuary key in their separate locks beside the starting cabin panel.','בית הקברות בלאקפיין / 1849\n\nהאבן של הקבר המרכזי מחליקה הצידה. מתחתיה מדרגות למנהרות קבורה עתיקות, ובהן צמתים ודרכים ללא מוצא. יש להביא פנס, סוללות ונשק. אין תאורה במעמקים.\n\nשלד רגיל נשבר משתי מכות גרזן או מירייה אחת. השומר המשוריין שבאולם הרחוק מזמן שלדים מהרצפה. שמונה פגיעות גרזן או רובה יחסלו אותו וגם את יתר השלדים. המפתח השני לשער תלוי בצווארו.\n\nכדי לפתוח את השער הצפוני צריך את הנתיך ושני המפתחות. סובב את מפתח המחקר ואת מפתח הקבורה במנעולים הנפרדים ליד הלוח שבבקתה הראשונה.')
}
for column,language in enumerate(('English','Hebrew')):
    path=ROOT/(language+'.json');data=json.loads(path.read_text(encoding='utf-8'));lookup={entry['id']:entry for entry in data['entries']}
    for key,values in STRINGS.items():
        if key in lookup:lookup[key]['value']=values[column]
        else:data['entries'].append({'id':key,'value':values[column]})
    path.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('Cemetery and two-key gate strings synchronized.')
