p = 'Assets/FreeRoam/Editor/MixamoSetup.cs'
s = open(p, encoding='utf-8', newline='').read()
key = 'Replace(System.Environment.NewLine, "; ");'
i = s.index(key) + len(key)
j = s.index('    }', i)
print(repr(s[i:j]))
s = s[:i] + '\r\n' + s[j:]
open(p, 'w', encoding='utf-8', newline='').write(s)
