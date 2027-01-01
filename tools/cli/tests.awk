# Read top-level declarations only. Function bodies can contain comments, strings and other functions.
function declaration(    name, sig) {
    gsub(/[[:space:]]+/, " ", header)
    if (header ~ /(^| )namespace /) {
        sub(/^.*namespace +/, "", header)
        ns = header
        sub(/ .*/, "", ns)
    }
    if (header ~ /(^| )pub fn /) {
        sub(/^.*pub fn /, "", header)
        name = header
        sub(/[^A-Za-z0-9_].*/, "", name)
        sig = substr(header, length(name)+1)
        gsub(/ +|UnityEngine\./, "", sig)
        if (name == "" || ns !~ /^[A-Za-z_][A-Za-z0-9_.]*$/ ||
            sig !~ /^\([a-zA-Z_][a-zA-Z0-9_]*:MonoBehaviour,[a-zA-Z_][a-zA-Z0-9_]*:i32\)->YieldInstruction$/) {
            print "engine test: invalid signature for " name " in " FILENAME ", expected (b:MonoBehaviour, step:i32) -> YieldInstruction" > "/dev/stderr"
            exit 1
        }
        print name, ns "." name
    }
    header = ""
}
FNR == 1 { ns = header = ""; depth = block = quoted = 0 }
{
    for (i=1; i<=length; i++) {
        c=substr($0,i,1)
        pair=substr($0,i,2)
        if (quoted) {
            if (c=="\\") i++
            else if (c=="\"") quoted=0
        } else if (block) {
            if (pair=="*/") { block=0; i++ }
        } else if (pair=="//") break
        else if (pair=="/*") { block=1; i++ }
        else if (c=="\"") quoted=1
        else if (c=="{") { if (!depth) declaration(); depth++ }
        else if (c=="}") depth--
        else if (!depth) header=header c
    }
    if (!depth) { header=header " "; gsub(/[[:space:]]+/, " ", header) }
}
