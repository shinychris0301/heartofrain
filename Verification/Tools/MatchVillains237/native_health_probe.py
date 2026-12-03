"""One bounded retry of a read-only recorder probe; never resumes an ERROR."""
import subprocess


def retry_read_only_probe(probe, suspend):
    try:
        return probe()
    except (subprocess.TimeoutExpired, RuntimeError) as error:
        timeout = isinstance(error, subprocess.TimeoutExpired) or (
            str(error).startswith("Command '") and " timed out after " in str(error))
        if not timeout:
            raise
        # The caller publishes native_ready=False without refreshing health_utc.
        # A second failure propagates to the original recorder error/cleanup path.
        suspend(str(error))
        return probe()
