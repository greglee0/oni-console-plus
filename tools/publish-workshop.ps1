# Shows or updates the Workshop item through the running Steam client, which must be signed in as the item's owner.
# Without -Submit nothing is changed. -RefreshImages replaces the page's images; -Public makes the item visible to everyone.
param([Parameter(Mandatory)][string]$GamePath,[uint64]$Item=3859177580,[string]$Content='',[string]$ChangeNote='',[string]$Description='',[switch]$Public,[switch]$Submit,[switch]$RefreshImages)
$ErrorActionPreference='Stop'
$data="$GamePath\OxygenNotIncluded_Data"; $env:SteamAppId='457140'
[void][Runtime.InteropServices.NativeLibrary]::Load("$data\Plugins\x86_64\steam_api64.dll")
Add-Type -Path "$data\Managed\com.rlabrecque.steamworks.net.dll"
if(![Steamworks.SteamAPI]::Init()){throw 'Steam is not running, or the game is not in this account.'}
function Wait-Steam($call,[type]$type,[int]$seconds){
  $end=(Get-Date).AddSeconds($seconds); $failed=$false
  while(![Steamworks.SteamUtils]::IsAPICallCompleted($call,[ref]$failed)){
    [Steamworks.SteamAPI]::RunCallbacks(); Start-Sleep -Milliseconds 100
    if((Get-Date) -gt $end){throw "Steam did not answer within $seconds s"}
  }
  $size=[Runtime.InteropServices.Marshal]::SizeOf([type]$type); $buffer=[Runtime.InteropServices.Marshal]::AllocHGlobal($size)
  try{
    $id=$type.GetField('k_iCallback').GetRawConstantValue()
    if(![Steamworks.SteamUtils]::GetAPICallResult($call,$buffer,$size,$id,[ref]$failed) -or $failed){throw "Steam call failed: $($type.Name)"}
    [Runtime.InteropServices.Marshal]::PtrToStructure($buffer,[type]$type)
  } finally {[Runtime.InteropServices.Marshal]::FreeHGlobal($buffer)}
}
try{
  if(![Steamworks.SteamUser]::BLoggedOn()){throw 'The Steam client is offline. Signing in with SteamCMD does that to a running client.'}
  $ugc=[Steamworks.SteamUGC]; $file=[Steamworks.PublishedFileId_t]::new($Item)
  $query=$ugc::CreateQueryUGCDetailsRequest([Steamworks.PublishedFileId_t[]]@($file),1)
  [void]$ugc::SetReturnAdditionalPreviews($query,$true); [void]$ugc::SetReturnLongDescription($query,$true); [void]$ugc::SetAllowCachedResponse($query,0)
  $answer=Wait-Steam ($ugc::SendQueryUGCRequest($query)) ([Steamworks.SteamUGCQueryCompleted_t]) 30
  if($answer.m_eResult -ne [Steamworks.EResult]::k_EResultOK){throw "Steam could not look up the item: $($answer.m_eResult)"}
  $details=[Steamworks.SteamUGCDetails_t]::new(); [void]$ugc::GetQueryUGCResult($query,0,[ref]$details)
  $previews=$ugc::GetQueryUGCNumAdditionalPreviews($query,0); [void]$ugc::ReleaseQueryUGCRequest($query)
  $mine=$details.m_ulSteamIDOwner -eq [Steamworks.SteamUser]::GetSteamID().m_SteamID
  "result=$($details.m_eResult) title=$($details.m_rgchTitle) visibility=$($details.m_eVisibility) owner_is_me=$mine extra_images=$previews size=$($details.m_nFileSize) updated=$($details.m_rtimeUpdated)"
  if(!$Submit){$details.m_rgchDescription; return}
  if(!$mine){throw 'This account does not own the item.'}

  # The content folder holds exactly what players download.
  if($Content){
    $names=(Get-ChildItem $Content -Recurse -File).Name | Sort-Object
    if(Compare-Object $names @('ONIConsolePlus.dll','mod.yaml','mod_info.yaml')){throw "Unexpected content: $names"}
  }
  $shots=Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\screenshots'
  $update=$ugc::StartItemUpdate([Steamworks.AppId_t]::new(457140),$file)
  $ok=$true
  if($Public){$ok=$ugc::SetItemVisibility($update,[Steamworks.ERemoteStoragePublishedFileVisibility]::k_ERemoteStoragePublishedFileVisibilityPublic)}
  if($Description){$ok=$ok -and $ugc::SetItemDescription($update,[IO.File]::ReadAllText((Resolve-Path $Description)))}
  if($Content){$ok=$ok -and $ugc::SetItemContent($update,(Resolve-Path $Content).Path)}
  if($RefreshImages){
    $images='placing-plants','building-materials','map-tool','duplicant-editor','choose-starting-duplicants','duplicant-designer','printing-pod','care-packages','settings' | ForEach-Object {(Resolve-Path "$shots\$_.jpg").Path}
    $ok=$ok -and $ugc::SetItemPreview($update,(Resolve-Path "$shots\console-generator.jpg").Path)
    for($i=[int]$previews-1;$i -ge 0;$i--){$ok=$ok -and $ugc::RemoveItemPreview($update,$i)}
    foreach($image in $images){$ok=$ok -and $ugc::AddItemPreviewFile($update,$image,[Steamworks.EItemPreviewType]::k_EItemPreviewType_Image)}
  }
  if(!$ok){throw 'Steam refused one of the changes; nothing was submitted.'}
  $result=Wait-Steam ($ugc::SubmitItemUpdate($update,$ChangeNote)) ([Steamworks.SubmitItemUpdateResult_t]) 100
  "submitted: $($result.m_eResult) needs_agreement=$($result.m_bUserNeedsToAcceptWorkshopLegalAgreement)"
  if($result.m_eResult -ne [Steamworks.EResult]::k_EResultOK){throw "Steam update failed: $($result.m_eResult)"}
} finally {[Steamworks.SteamAPI]::Shutdown()}
