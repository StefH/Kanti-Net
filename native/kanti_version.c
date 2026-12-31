#include "kt.h"

/* The upstream engine exposes KT_VERSION as a macro, not a version function to import. */
const char *kanti_net_version(void)
{
	return KT_VERSION;
}
