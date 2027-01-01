$ErrorActionPreference='Stop'
function Get-Quantile($values,$q=0.5){
    $sorted=[double[]]$values
    [array]::Sort($sorted)
    $sorted[[int][math]::Ceiling($sorted.Length*$q)-1]
}
$summary=foreach($tag in 'D1full','D9full','D25full','D49full','D49lod'){
    $times=foreach($trial in 1..3){
        $setting=Get-Content "$PSScriptRoot/$tag-$trial.txt" | Where-Object { $_ -like 'setup_ms=*' }
        [double]$setting.Split('=')[1]
    }
    $data=foreach($trial in 1..3){
        $rows=Import-Csv "$PSScriptRoot/$tag-$trial.csv"
        if($rows.Count -ne 870){throw "$tag-$trial"}
        $rows
    }
    foreach($group in ($data | Group-Object view)){
        $v=$group.Group
        $n=[int]($v.Count/3)
        $gc=foreach($i in 0..2){
            ($v[($i*$n)..(($i+1)*$n-1)] | Measure-Object gc_bytes -Sum).Sum
        }
        [pscustomobject]@{
            mode=$tag; view=$group.Name; setup=Get-Quantile $times
            ms=Get-Quantile $v.ms; p95=Get-Quantile $v.ms .95; peak=Get-Quantile $v.ms 1
            cpu=Get-Quantile $v.cpu_ms; gpuMax=Get-Quantile $v.gpu_ms 1
            draws=Get-Quantile $v.draws; tris=Get-Quantile $v.triangles
            visible=Get-Quantile $v.visible; MiB=[math]::Round((Get-Quantile $v.unity_bytes)/1MB,1)
            GC=Get-Quantile $gc; far=Get-Quantile $v.far; active=Get-Quantile $v.interior
            created=Get-Quantile $v.created
        }
    }
}
$summary | Export-Csv "$PSScriptRoot/summary.csv" -NoTypeInformation -Encoding UTF8
