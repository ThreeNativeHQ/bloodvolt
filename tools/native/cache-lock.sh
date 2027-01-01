# Keep descriptor 9 open in the build shell until the archive is complete.
mkdir -p .cache
exec 9>.cache/lock
if command -v flock >/dev/null; then
    flock 9
else
    # macOS supplies flock through Perl.
    perl -e 'open my $lock, ">&=9" or die $!; flock $lock, 2 or die $!'
fi
