import { redirect } from 'next/navigation';

/** The audit screen became the activity journal: old links and bookmarks land there. */
export default function AuditRedirect() {
  redirect('/settings/activity');
}
